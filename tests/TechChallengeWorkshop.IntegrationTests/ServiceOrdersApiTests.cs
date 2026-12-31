using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class ServiceOrdersApiTests : IAsyncLifetime
{
    private const string Url = "/api/service-orders";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly MySqlIntegrationFixture _fixture;
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;
    private readonly User _attendant = NewUser(UserRoleEnum.Attendant);
    private readonly Customer _customer = NewCustomer();
    private readonly Customer _otherCustomer = NewCustomer();
    private readonly Vehicle _vehicle;

    public ServiceOrdersApiTests(MySqlIntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture.ConnectionString);
        _client = _factory.CreateAuthenticatedClient(_attendant);
        _vehicle = new Vehicle(_customer.Id, new Plate(NewPlate()), "Fiat", "Uno", 2010);
    }

    public async Task InitializeAsync()
    {
        await using var db = _fixture.CreateContext();
        db.AddRange(_attendant, _customer, _otherCustomer, _vehicle);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using (var db = _fixture.CreateContext())
        {
            await db.ServiceOrders.Where(s => s.VehicleId == _vehicle.Id).ExecuteDeleteAsync();
            await db.Vehicles.Where(v => v.Id == _vehicle.Id).ExecuteDeleteAsync();
            await db.Customers.Where(c => c.Id == _customer.Id || c.Id == _otherCustomer.Id).ExecuteDeleteAsync();
            await db.Users.Where(u => u.Id == _attendant.Id).ExecuteDeleteAsync();
        }

        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Post_WithValidData_ReturnsCreatedServiceOrderAsReceived()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);

        using var response = await _client.PostAsJsonAsync(Url, Body());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Received", json.GetProperty("status").GetString());

        var created = json.Deserialize<ServiceOrderResponse>(JsonOptions)!;
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(_customer.Id, created.CustomerId);
        Assert.Equal(_vehicle.Id, created.VehicleId);
        Assert.Equal(_attendant.Id, created.ResponsibleId);
        Assert.InRange(created.OpenedAt, before, DateTime.UtcNow.AddSeconds(1));
        Assert.EndsWith($"{Url}/{created.Id}", response.Headers.Location!.ToString());

        var retrieved = await _client.GetFromJsonAsync<ServiceOrderResponse>(response.Headers.Location, JsonOptions);
        Assert.Equal(DateTimeKind.Utc, retrieved!.OpenedAt.Kind);
        Assert.Equal(created.OpenedAt, retrieved.OpenedAt, TimeSpan.FromMilliseconds(1));
        Assert.Equal(created, retrieved with { OpenedAt = created.OpenedAt });
    }

    [Theory]
    [InlineData("customerId", null, "CustomerId")]
    [InlineData("vehicleId", null, "VehicleId")]
    [InlineData("customerId", "00000000-0000-0000-0000-000000000000", "CustomerId")]
    [InlineData("vehicleId", "00000000-0000-0000-0000-000000000000", "VehicleId")]
    public async Task Post_WithoutCustomerOrVehicle_ReturnsBadRequestNamingTheField(
        string property,
        string? value,
        string field)
    {
        var body = new Dictionary<string, object?> { ["customerId"] = _customer.Id, ["vehicleId"] = _vehicle.Id };
        body[property] = value;

        using var response = await _client.PostAsJsonAsync(Url, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(field, problem!.Errors.Keys);
        await AssertNoServiceOrderAsync();
    }

    [Fact]
    public async Task Post_WithUnknownCustomer_ReturnsBadRequest() =>
        await AssertRejectedAsync(Body(customerId: Guid.NewGuid()), "CustomerId: o cliente informado não existe.");

    [Fact]
    public async Task Post_WithUnknownVehicle_ReturnsBadRequest() =>
        await AssertRejectedAsync(Body(vehicleId: Guid.NewGuid()), "VehicleId: o veículo informado não existe.");

    [Fact]
    public async Task Post_WithVehicleOfAnotherCustomer_ReturnsBadRequest() =>
        await AssertRejectedAsync(
            Body(customerId: _otherCustomer.Id),
            "O veículo informado não pertence ao cliente.");

    [Fact]
    public async Task Post_WithTokenOfUnknownUser_ReturnsBadRequest()
    {
        using var client = _factory.CreateAuthenticatedClient(UserRoleEnum.Attendant);

        using var response = await client.PostAsJsonAsync(Url, Body());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertNoServiceOrderAsync();
    }

    [Theory]
    [InlineData(ServiceOrderStatusEnum.Received)]
    [InlineData(ServiceOrderStatusEnum.UnderDiagnosis)]
    [InlineData(ServiceOrderStatusEnum.AwaitingApproval)]
    [InlineData(ServiceOrderStatusEnum.InProgress)]
    [InlineData(ServiceOrderStatusEnum.Paused)]
    [InlineData(ServiceOrderStatusEnum.Completed)]
    public async Task Post_WhenTheVehicleHasAnOpenServiceOrder_ReturnsConflict(ServiceOrderStatusEnum status)
    {
        var existing = await OpenAsync();
        await SetStatusAsync(existing.Id, status);

        using var response = await _client.PostAsJsonAsync(Url, Body());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Já existe uma ordem de serviço em aberto para este veículo.", problem?.Detail);
        Assert.Equal(1, await CountServiceOrdersAsync());
    }

    [Fact]
    public async Task Post_AfterThePreviousServiceOrdersWereDelivered_ReturnsCreated()
    {
        for (var visit = 0; visit < 2; visit++)
        {
            var delivered = await OpenAsync();
            await SetStatusAsync(delivered.Id, ServiceOrderStatusEnum.Delivered);
        }

        await OpenAsync();

        Assert.Equal(3, await CountServiceOrdersAsync());
    }

    [Fact]
    public async Task PatchStatus_ThroughTheWholeLifecycle_UpdatesTheOrderAndKeepsTheHistory()
    {
        ServiceOrderStatusEnum[] lifecycle =
        [
            ServiceOrderStatusEnum.UnderDiagnosis,
            ServiceOrderStatusEnum.AwaitingApproval,
            ServiceOrderStatusEnum.InProgress,
            ServiceOrderStatusEnum.Paused,
            ServiceOrderStatusEnum.InProgress,
            ServiceOrderStatusEnum.Completed,
            ServiceOrderStatusEnum.Delivered
        ];
        var created = await OpenAsync();

        foreach (var status in lifecycle)
        {
            using var response = await PatchStatusAsync(created.Id, status);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var changed = await response.Content.ReadFromJsonAsync<ServiceOrderResponse>(JsonOptions);
            Assert.Equal(created.Id, changed!.Id);
            Assert.Equal(status, changed.Status);
        }

        var history = await GetHistoryAsync(created.Id);
        Assert.Equal([ServiceOrderStatusEnum.Received, .. lifecycle], history.Select(change => change.Status));
        Assert.Equal(
            [null, ServiceOrderStatusEnum.Received, .. lifecycle.SkipLast(1)],
            history.Select(change => change.PreviousStatus));
        Assert.All(history, change => Assert.Equal(_attendant.Id, change.ResponsibleId));
        Assert.All(history, change => Assert.Equal(DateTimeKind.Utc, change.ChangedAt.Kind));

        await OpenAsync();
    }

    [Fact]
    public async Task PatchStatus_WithTransitionNotAllowed_ReturnsConflictAndChangesNothing()
    {
        var created = await OpenAsync();

        using var response = await PatchStatusAsync(created.Id, ServiceOrderStatusEnum.Delivered);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("A ordem de serviço não pode passar de Recebida para Entregue.", problem?.Detail);
        await AssertStillReceivedAsync(created.Id);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"status":null}""")]
    [InlineData("""{"status":"Cancelled"}""")]
    [InlineData("""{"status":99}""")]
    [InlineData("""{"status":2}""")]
    [InlineData("""{"status":"2"}""")]
    [InlineData("""{"status":"Received, UnderDiagnosis"}""")]
    [InlineData("""{"status":"UnderDiagnosis,UnderDiagnosis"}""")]
    public async Task PatchStatus_WithMissingOrUnknownStatus_ReturnsBadRequestAndChangesNothing(string body)
    {
        var created = await OpenAsync();
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        using var response = await _client.PatchAsync($"{Url}/{created.Id}/status", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertStillReceivedAsync(created.Id);
    }

    [Fact]
    public async Task PatchStatus_WithUnknownServiceOrder_ReturnsNotFound()
    {
        using var response = await PatchStatusAsync(Guid.NewGuid(), ServiceOrderStatusEnum.UnderDiagnosis);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PatchStatus_WithoutTokenOrWithUnknownUser_IsRejectedAndChangesNothing()
    {
        var created = await OpenAsync();
        using var anonymous = _factory.CreateClient();
        using var unknown = _factory.CreateAuthenticatedClient(UserRoleEnum.Mechanic);

        using var withoutToken = await PatchStatusAsync(created.Id, ServiceOrderStatusEnum.UnderDiagnosis, anonymous);
        using var withUnknownUser = await PatchStatusAsync(created.Id, ServiceOrderStatusEnum.UnderDiagnosis, unknown);

        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, withUnknownUser.StatusCode);
        await AssertStillReceivedAsync(created.Id);
    }

    [Fact]
    public async Task PatchStatus_WithSimultaneousRequests_RecordsTheChangeOnlyOnce()
    {
        var created = await OpenAsync();

        var statuses = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            using var response = await PatchStatusAsync(created.Id, ServiceOrderStatusEnum.UnderDiagnosis);
            return response.StatusCode;
        }));

        Assert.Single(statuses, HttpStatusCode.OK);
        Assert.Equal(9, statuses.Count(status => status == HttpStatusCode.Conflict));
        Assert.Equal(2, (await GetHistoryAsync(created.Id)).Count);
    }

    [Fact]
    public async Task Requests_WithoutToken_AreRejected()
    {
        using var anonymous = _factory.CreateClient();

        using var post = await anonymous.PostAsJsonAsync(Url, Body());
        using var get = await anonymous.GetAsync($"{Url}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
    }

    [Fact]
    public async Task Mechanic_CanReadButCannotOpenServiceOrders()
    {
        var created = await OpenAsync();
        using var mechanic = _factory.CreateAuthenticatedClient(UserRoleEnum.Mechanic);

        using var get = await mechanic.GetAsync($"{Url}/{created.Id}");
        using var post = await mechanic.PostAsJsonAsync(Url, Body());

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);
    }

    [Fact]
    public async Task Get_WithUnknownId_ReturnsNotFound()
    {
        using var response = await _client.GetAsync($"{Url}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Ordem de serviço não encontrada", problem?.Title);
    }

    [Fact]
    public async Task DeletingCustomerWithServiceOrder_ReturnsConflictAndKeepsEverything()
    {
        var created = await OpenAsync();

        using var customer = await _client.DeleteAsync($"/api/customers/{_customer.Id}");

        Assert.Equal(HttpStatusCode.Conflict, customer.StatusCode);
        await using var db = _fixture.CreateContext();
        Assert.True(await db.ServiceOrders.AnyAsync(s => s.Id == created.Id));
        Assert.True(await db.Vehicles.AnyAsync(v => v.Id == _vehicle.Id));
        Assert.True(await db.Customers.AnyAsync(c => c.Id == _customer.Id));
    }

    [Fact]
    public async Task ServiceOrderTable_RejectsDeletingTheVehicleThroughTheForeignKey()
    {
        await OpenAsync();
        await using var db = _fixture.CreateContext();
        db.Vehicles.Remove(await db.Vehicles.SingleAsync(v => v.Id == _vehicle.Id));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Theory]
    [InlineData(ServiceOrderStatusEnum.Received)]
    [InlineData(ServiceOrderStatusEnum.Delivered)]
    public async Task DeletingVehicleWithServiceOrder_ReturnsConflictAndKeepsEverything(ServiceOrderStatusEnum status)
    {
        var created = await OpenAsync();
        await SetStatusAsync(created.Id, status);

        using var response = await _client.DeleteAsync($"/api/vehicles/{_vehicle.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("O veículo possui ordens de serviço e não pode ser excluído.", problem?.Detail);
        await using var db = _fixture.CreateContext();
        Assert.True(await db.ServiceOrders.AnyAsync(s => s.Id == created.Id));
        Assert.True(await db.Vehicles.AnyAsync(v => v.Id == _vehicle.Id));
    }

    [Fact]
    public async Task Post_WithSimultaneousRequestsForTheSameVehicle_OpensOnlyOneServiceOrder()
    {
        for (var round = 1; round <= 5; round++)
        {
            var statuses = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
            {
                using var response = await _client.PostAsJsonAsync(Url, Body());
                return response.StatusCode;
            }));

            Assert.Single(statuses, HttpStatusCode.Created);
            Assert.Equal(9, statuses.Count(status => status == HttpStatusCode.Conflict));
            Assert.Equal(round, await CountServiceOrdersAsync());

            await using var db = _fixture.CreateContext();
            await db.ServiceOrders
                .Where(s => s.VehicleId == _vehicle.Id)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.Status, ServiceOrderStatusEnum.Delivered));
        }
    }

    [Fact]
    public async Task OpeningWhileDeletingTheVehicle_KeepsOnlyOneOfTheOperations()
    {
        var open = _client.PostAsJsonAsync(Url, Body());
        var delete = _client.DeleteAsync($"/api/vehicles/{_vehicle.Id}");

        using var opened = await open;
        using var deleted = await delete;

        await using var db = _fixture.CreateContext();
        var vehicleExists = await db.Vehicles.AnyAsync(v => v.Id == _vehicle.Id);
        Assert.Equal(vehicleExists ? HttpStatusCode.Created : HttpStatusCode.BadRequest, opened.StatusCode);
        Assert.Equal(vehicleExists ? HttpStatusCode.Conflict : HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(vehicleExists ? 1 : 0, await CountServiceOrdersAsync());
    }

    private async Task<ServiceOrderResponse> OpenAsync()
    {
        using var response = await _client.PostAsJsonAsync(Url, Body());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ServiceOrderResponse>(JsonOptions))!;
    }

    private Task<HttpResponseMessage> PatchStatusAsync(
        Guid id,
        ServiceOrderStatusEnum status,
        HttpClient? client = null) =>
        (client ?? _client).PatchAsJsonAsync($"{Url}/{id}/status", new { status = status.ToString() });

    private async Task<List<ServiceOrderStatusChange>> GetHistoryAsync(Guid id)
    {
        await using var db = _fixture.CreateContext();
        return await db.Set<ServiceOrderStatusChange>()
            .AsNoTracking()
            .Where(change => change.ServiceOrderId == id)
            .OrderBy(change => change.ChangedAt)
            .ToListAsync();
    }

    private async Task AssertStillReceivedAsync(Guid id)
    {
        await using var db = _fixture.CreateContext();
        Assert.Equal(ServiceOrderStatusEnum.Received, (await db.ServiceOrders.SingleAsync(s => s.Id == id)).Status);
        Assert.Equal(ServiceOrderStatusEnum.Received, Assert.Single(await GetHistoryAsync(id)).Status);
    }

    private async Task SetStatusAsync(Guid id, ServiceOrderStatusEnum status)
    {
        await using var db = _fixture.CreateContext();
        await db.ServiceOrders
            .Where(s => s.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(s => s.Status, status));
    }

    private async Task<int> CountServiceOrdersAsync()
    {
        await using var db = _fixture.CreateContext();
        return await db.ServiceOrders.CountAsync(s => s.VehicleId == _vehicle.Id);
    }

    private async Task AssertRejectedAsync(object body, string detail)
    {
        using var response = await _client.PostAsJsonAsync(Url, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(detail, problem?.Detail);
        await AssertNoServiceOrderAsync();
    }

    private async Task AssertNoServiceOrderAsync()
    {
        await using var db = _fixture.CreateContext();
        Assert.False(await db.ServiceOrders.AnyAsync(
            s => s.CustomerId == _customer.Id || s.CustomerId == _otherCustomer.Id));
    }

    private object Body(Guid? customerId = null, Guid? vehicleId = null) => new
    {
        customerId = customerId ?? _customer.Id,
        vehicleId = vehicleId ?? _vehicle.Id
    };

    private static User NewUser(UserRoleEnum role) =>
        new("Test User", $"it-{Guid.NewGuid():N}@example.test", "unused", role);

    private static Customer NewCustomer() =>
        new("Cliente OS", NewCpf(), "+5511987654321", $"it-{Guid.NewGuid():N}@example.test");

    private static string NewPlate()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        char Letter() => letters[Random.Shared.Next(letters.Length)];
        char Digit() => (char)('0' + Random.Shared.Next(10));

        return string.Concat(Letter(), Letter(), Letter(), Digit(), Letter(), Digit(), Digit());
    }

    private static Document NewCpf()
    {
        var digits = Random.Shared.Next(100_000_000, 1_000_000_000).ToString(CultureInfo.InvariantCulture);
        var first = CheckDigit(digits, [10, 9, 8, 7, 6, 5, 4, 3, 2]);
        var second = CheckDigit(digits + first, [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);

        return new Document($"{digits}{first}{second}", DocumentTypeEnum.CPF);
    }

    private static int CheckDigit(string digits, int[] weights)
    {
        var remainder = digits.Select((digit, index) => (digit - '0') * weights[index]).Sum() % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
