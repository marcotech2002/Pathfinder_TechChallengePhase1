using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.IntegrationTests;

// Issues #25 (public tracking API), #26 (no CPF/CNPJ exposed) and #27 (unpredictable token tied to one order)
[Collection(MySqlIntegrationCollection.Name)]
public sealed class TrackingApiTests : IAsyncLifetime
{
    private const string TrackingUrl = "/api/tracking";
    private const string ServiceOrdersUrl = "/api/service-orders";

    private readonly MySqlIntegrationFixture _fixture;
    private readonly ApiFactory _factory;
    private readonly HttpClient _attendant;
    private readonly HttpClient _anonymous;
    private readonly User _attendantUser = NewUser(UserRoleEnum.Attendant);
    private readonly Customer _person = new("Maria Acompanhamento", NewCpf(), "+5511987654321", $"it-{Guid.NewGuid():N}@example.test");
    private readonly Customer _company = new("Oficina Cliente LTDA", NewCnpj(), "+5511912345678", $"it-{Guid.NewGuid():N}@example.test");
    private readonly Vehicle _personVehicle;
    private readonly Vehicle _companyVehicle;
    private readonly List<Guid> _openedIds = [];

    public TrackingApiTests(MySqlIntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture.ConnectionString);
        _attendant = _factory.CreateAuthenticatedClient(_attendantUser);
        _anonymous = _factory.CreateClient();
        _personVehicle = new Vehicle(_person.Id, new Plate(NewPlate()), "Fiat", "Uno", 2010);
        _companyVehicle = new Vehicle(_company.Id, new Plate(NewPlate()), "Volkswagen", "Gol", 2015);
    }

    public async Task InitializeAsync()
    {
        await using var db = _fixture.CreateContext();
        db.AddRange(_attendantUser, _person, _company, _personVehicle, _companyVehicle);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using (var db = _fixture.CreateContext())
        {
            var vehicleIds = new[] { _personVehicle.Id, _companyVehicle.Id };
            await db.ServiceOrders.Where(s => vehicleIds.Contains(s.VehicleId)).ExecuteDeleteAsync();
            await db.Vehicles.Where(v => vehicleIds.Contains(v.Id)).ExecuteDeleteAsync();
            await db.Customers.Where(c => c.Id == _person.Id || c.Id == _company.Id).ExecuteDeleteAsync();
            await db.Users.Where(u => u.Id == _attendantUser.Id).ExecuteDeleteAsync();
        }

        _attendant.Dispose();
        _anonymous.Dispose();
        _factory.Dispose();
    }

    // #27

    [Fact]
    public async Task Open_ReturnsAnUnpredictableTokenAndStoresOnlyItsHash()
    {
        var (serviceOrderId, token) = await OpenAsync(_person, _personVehicle);

        Assert.Matches("^[A-Za-z0-9_-]{43}$", token);

        await using var db = _fixture.CreateContext();
        var stored = await db.ServiceOrders.AsNoTracking().SingleAsync(s => s.Id == serviceOrderId);
        Assert.Equal(Sha256(token), stored.TrackingTokenHash);
        Assert.NotEqual(token, stored.TrackingTokenHash);
    }

    [Fact]
    public async Task Open_TokenIsNotDerivedFromTheDocumentThePlateOrTheIdentifiers()
    {
        var (serviceOrderId, token) = await OpenAsync(_person, _personVehicle);

        foreach (var value in new[]
                 {
                     _person.Document.Number, _personVehicle.LicensePlate.Number,
                     serviceOrderId.ToString(), serviceOrderId.ToString("N"),
                     _person.Id.ToString("N"), _personVehicle.Id.ToString("N")
                 })
        {
            Assert.DoesNotContain(value, token, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task EachToken_ResolvesOnlyToItsOwnServiceOrder()
    {
        var (personOrderId, personToken) = await OpenAsync(_person, _personVehicle);
        var (companyOrderId, companyToken) = await OpenAsync(_company, _companyVehicle);

        Assert.NotEqual(personToken, companyToken);
        Assert.Equal(personOrderId, (await TrackJsonAsync(personToken)).GetProperty("serviceOrderId").GetGuid());
        Assert.Equal(companyOrderId, (await TrackJsonAsync(companyToken)).GetProperty("serviceOrderId").GetGuid());
    }

    [Fact]
    public async Task Track_IgnoresAnyIdentifierSentWithTheToken()
    {
        var (personOrderId, personToken) = await OpenAsync(_person, _personVehicle);
        var (companyOrderId, _) = await OpenAsync(_company, _companyVehicle);

        using var response = await _anonymous.PostAsJsonAsync(
            $"{TrackingUrl}?serviceOrderId={companyOrderId}",
            new { token = personToken, serviceOrderId = companyOrderId, id = companyOrderId });

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(personOrderId, json.GetProperty("serviceOrderId").GetGuid());
    }

    [Fact]
    public async Task IssueTrackingToken_InvalidatesThePreviousToken()
    {
        var (serviceOrderId, oldToken) = await OpenAsync(_person, _personVehicle);

        using var response = await _attendant.PostAsync($"{ServiceOrdersUrl}/{serviceOrderId}/tracking-token", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(serviceOrderId, json.GetProperty("serviceOrderId").GetGuid());
        var newToken = json.GetProperty("trackingToken").GetString()!;
        Assert.NotEqual(oldToken, newToken);

        Assert.Equal(HttpStatusCode.NotFound, (await TrackAsync(oldToken)).StatusCode);
        Assert.Equal(serviceOrderId, (await TrackJsonAsync(newToken)).GetProperty("serviceOrderId").GetGuid());
    }

    [Fact]
    public async Task IssueTrackingToken_ForAnOrderWithoutToken_EnablesTracking()
    {
        var serviceOrder = new ServiceOrder(_person.Id, _personVehicle, _attendantUser.Id);
        await using (var db = _fixture.CreateContext())
        {
            db.ServiceOrders.Add(serviceOrder);
            await db.SaveChangesAsync();
        }

        using var response = await _attendant.PostAsync($"{ServiceOrdersUrl}/{serviceOrder.Id}/tracking-token", null);
        var token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("trackingToken").GetString()!;

        Assert.Equal(serviceOrder.Id, (await TrackJsonAsync(token)).GetProperty("serviceOrderId").GetGuid());
    }

    [Fact]
    public async Task IssueTrackingToken_ChecksTheServiceOrderAndTheRole()
    {
        var (serviceOrderId, token) = await OpenAsync(_person, _personVehicle);
        using var mechanic = _factory.CreateAuthenticatedClient(UserRoleEnum.Mechanic);
        using var manager = _factory.CreateAuthenticatedClient(UserRoleEnum.Manager);

        using var unknown = await _attendant.PostAsync($"{ServiceOrdersUrl}/{Guid.NewGuid()}/tracking-token", null);
        using var anonymous = await _anonymous.PostAsync($"{ServiceOrdersUrl}/{serviceOrderId}/tracking-token", null);
        using var forbidden = await mechanic.PostAsync($"{ServiceOrdersUrl}/{serviceOrderId}/tracking-token", null);

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TrackAsync(token)).StatusCode);

        using var allowed = await manager.PostAsync($"{ServiceOrdersUrl}/{serviceOrderId}/tracking-token", null);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task GetServiceOrder_NeverReturnsTheTokenOrItsHash()
    {
        var (serviceOrderId, token) = await OpenAsync(_person, _personVehicle);

        var body = await _attendant.GetStringAsync($"{ServiceOrdersUrl}/{serviceOrderId}");

        Assert.DoesNotContain(token, body);
        Assert.DoesNotContain(Sha256(token), body);
        Assert.DoesNotContain("tracking", body, StringComparison.OrdinalIgnoreCase);
    }

    // #25

    [Fact]
    public async Task Track_WithAValidToken_ReturnsTheProgressWithoutSignIn()
    {
        var (serviceOrderId, token) = await OpenAsync(_person, _personVehicle);

        using var response = await TrackAsync(token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(serviceOrderId, json.GetProperty("serviceOrderId").GetGuid());
        Assert.Equal("Received", json.GetProperty("status").GetString());
        Assert.True(json.GetProperty("openedAt").GetDateTime() > DateTime.UtcNow.AddMinutes(-5));
        Assert.Equal("Fiat", json.GetProperty("vehicleBrand").GetString());
        Assert.Equal("Uno", json.GetProperty("vehicleModel").GetString());
        Assert.Equal(
            ["serviceOrderId", "status", "openedAt", "vehicleBrand", "vehicleModel"],
            json.EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public async Task Track_ShowsTheCurrentStatus()
    {
        var (serviceOrderId, token) = await OpenAsync(_person, _personVehicle);
        await using (var db = _fixture.CreateContext())
        {
            await db.ServiceOrders.Where(s => s.Id == serviceOrderId)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.Status, ServiceOrderStatusEnum.InProgress));
        }

        Assert.Equal("InProgress", (await TrackJsonAsync(token)).GetProperty("status").GetString());
    }

    [Theory]
    [InlineData("""{ "token": "q8Xh3k2-Vb_9mZt0LpQwErTyUiOpAsDfGhJkLzXcVbN" }""")]
    [InlineData("""{ "token": "token-mal-formado" }""")]
    [InlineData("""{ "token": "" }""")]
    [InlineData("""{ "token": null }""")]
    [InlineData("""{ }""")]
    public async Task Track_WithAnInvalidToken_ReturnsTheSameNotFoundWithoutServiceOrderData(string body)
    {
        await OpenAsync(_person, _personVehicle);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await _anonymous.PostAsync(TrackingUrl, content);

        await AssertInvalidTokenAsync(response);
    }

    [Fact]
    public async Task Track_WithAnOversizedToken_ReturnsTheSameNotFound()
    {
        using var response = await TrackAsync(new string('a', 10_000));

        await AssertInvalidTokenAsync(response);
    }

    [Fact]
    public async Task OpenApi_DescribesTheTrackingEndpointAsPublic()
    {
        var document = await _anonymous.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var operation = document.GetProperty("paths").GetProperty(TrackingUrl).GetProperty("post");
        Assert.False(operation.TryGetProperty("security", out _));
        Assert.True(operation.GetProperty("responses").TryGetProperty("200", out _));
        Assert.True(operation.GetProperty("responses").TryGetProperty("404", out _));
        Assert.True(operation.GetProperty("responses").TryGetProperty("429", out _));
    }

    // #26

    [Fact]
    public async Task Track_NeverExposesTheCustomersPersonalData()
    {
        var (_, personToken) = await OpenAsync(_person, _personVehicle);
        var (_, companyToken) = await OpenAsync(_company, _companyVehicle);

        foreach (var (customer, vehicle, token) in new[] { (_person, _personVehicle, personToken), (_company, _companyVehicle, companyToken) })
        {
            using var success = await TrackAsync(token);
            Assert.Equal(HttpStatusCode.OK, success.StatusCode);
            AssertHasNoPersonalData(await success.Content.ReadAsStringAsync(), customer, vehicle);
        }

        // Error responses for tokens made from the documents themselves
        foreach (var customer in new[] { _person, _company })
        {
            foreach (var attempt in new[] { customer.Document.Number, FormatDocument(customer.Document), customer.Email })
            {
                using var error = await TrackAsync(attempt);
                Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
                AssertHasNoPersonalData(await error.Content.ReadAsStringAsync(), customer, customer == _person ? _personVehicle : _companyVehicle);
            }
        }
    }

    // Rate limit

    [Fact]
    public async Task Track_AboveTheLimitPerClient_ReturnsTooManyRequests()
    {
        using var limitedFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:Tracking:PermitLimit", "3");
            builder.UseSetting("RateLimiting:Tracking:WindowSeconds", "60");
        });
        using var client = limitedFactory.CreateClient();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            using var allowed = await client.PostAsJsonAsync(TrackingUrl, new { token = "token-inexistente" });
            Assert.Equal(HttpStatusCode.NotFound, allowed.StatusCode);
        }

        using var limited = await client.PostAsJsonAsync(TrackingUrl, new { token = "token-inexistente" });

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal("application/problem+json", limited.Content.Headers.ContentType?.MediaType);
        Assert.True(limited.Headers.Contains("Retry-After"));
        var problem = await limited.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Muitas requisições", problem!.Title);
    }

    private async Task<(Guid ServiceOrderId, string Token)> OpenAsync(Customer customer, Vehicle vehicle)
    {
        using var response = await _attendant.PostAsJsonAsync(ServiceOrdersUrl, new { customerId = customer.Id, vehicleId = vehicle.Id });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = json.GetProperty("id").GetGuid();
        _openedIds.Add(id);
        return (id, json.GetProperty("trackingToken").GetString()!);
    }

    private Task<HttpResponseMessage> TrackAsync(string token) =>
        _anonymous.PostAsJsonAsync(TrackingUrl, new { token });

    private async Task<JsonElement> TrackJsonAsync(string token)
    {
        using var response = await TrackAsync(token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task AssertInvalidTokenAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Token de acompanhamento inválido", json.GetProperty("title").GetString());
        Assert.Equal("O token informado não corresponde a nenhuma ordem de serviço.", json.GetProperty("detail").GetString());
        Assert.False(json.TryGetProperty("serviceOrderId", out _));
        Assert.False(json.TryGetProperty("status", out _) && json.GetProperty("status").ValueKind == JsonValueKind.String);
    }

    private static void AssertHasNoPersonalData(string body, Customer customer, Vehicle vehicle)
    {
        foreach (var value in new[]
                 {
                     customer.Document.Number, FormatDocument(customer.Document), customer.Name,
                     customer.Email, customer.Phone, customer.Phone.TrimStart('+'),
                     vehicle.LicensePlate.Number, customer.Id.ToString()
                 })
        {
            Assert.DoesNotContain(value, body, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string FormatDocument(Document document)
    {
        var n = document.Number;
        return document.Type == DocumentTypeEnum.CPF
            ? $"{n[..3]}.{n[3..6]}.{n[6..9]}-{n[9..]}"
            : $"{n[..2]}.{n[2..5]}.{n[5..8]}/{n[8..12]}-{n[12..]}";
    }

    private static string Sha256(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static User NewUser(UserRoleEnum role) =>
        new("Test User", $"it-{Guid.NewGuid():N}@example.test", "unused", role);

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

    private static Document NewCnpj()
    {
        var digits = Random.Shared.Next(10_000_000, 100_000_000).ToString(CultureInfo.InvariantCulture) + "0001";
        var first = CheckDigit(digits, [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
        var second = CheckDigit(digits + first, [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);

        return new Document($"{digits}{first}{second}", DocumentTypeEnum.CNPJ);
    }

    private static int CheckDigit(string digits, int[] weights)
    {
        var remainder = digits.Select((digit, index) => (digit - '0') * weights[index]).Sum() % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
