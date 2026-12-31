using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.IntegrationTests;

// Issue #20: the diagnosis is linked to the SO; each item can be viewed alongside the diagnosis;
// a diagnosis cannot be associated with a nonexistent SO; recording it does not start additional repairs
[Collection(MySqlIntegrationCollection.Name)]
public sealed class ServiceOrderDiagnosisApiTests : IAsyncLifetime
{
    private readonly MySqlIntegrationFixture _fixture;
    private readonly ApiFactory _factory;
    private readonly HttpClient _mechanic;
    private readonly User _mechanicUser = NewUser(UserRoleEnum.Mechanic);
    private readonly User _attendantUser = NewUser(UserRoleEnum.Attendant);
    private readonly Customer _customer = new("Cliente Diagnóstico", NewCpf(), "+5511987654321", $"it-{Guid.NewGuid():N}@example.test");
    private readonly CatalogService _alignment = new($"Alinhamento {Guid.NewGuid():N}", null, new Money(120.50m), 60);
    private readonly CatalogService _oilChange = new($"Troca de óleo {Guid.NewGuid():N}", null, new Money(80m), 30);
    private readonly CatalogService _removedService = new($"Removido {Guid.NewGuid():N}", null, new Money(10m), 10);
    private readonly PartConsumable _oil = new($"OLEO-{Guid.NewGuid():N}", "Óleo 5W30", null, PartConsumableTypeEnum.Consumable, new Money(45.90m));
    private readonly PartConsumable _filter = new($"FILTRO-{Guid.NewGuid():N}", "Filtro de óleo", null, PartConsumableTypeEnum.Part, new Money(32m));
    private readonly PartConsumable _inactivePart = new($"INATIVA-{Guid.NewGuid():N}", "Peça inativa", null, PartConsumableTypeEnum.Part, new Money(5m));
    private readonly Vehicle _vehicle;
    private readonly ServiceOrder _serviceOrder;

    public ServiceOrderDiagnosisApiTests(MySqlIntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture.ConnectionString);
        _mechanic = _factory.CreateAuthenticatedClient(_mechanicUser);
        _vehicle = new Vehicle(_customer.Id, new Plate(NewPlate()), "Fiat", "Uno", 2010);
        _serviceOrder = new ServiceOrder(_customer.Id, _vehicle, _attendantUser.Id);
        _removedService.Deactivate();
        _inactivePart.Deactivate();
    }

    private string Url => $"/api/service-orders/{_serviceOrder.Id}/diagnosis";

    public async Task InitializeAsync()
    {
        await using var db = _fixture.CreateContext();
        db.AddRange(
            _mechanicUser, _attendantUser, _customer, _vehicle,
            _alignment, _oilChange, _removedService, _oil, _filter, _inactivePart,
            _serviceOrder);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using (var db = _fixture.CreateContext())
        {
            // The items go with the order (ON DELETE CASCADE)
            await db.ServiceOrders.Where(s => s.Id == _serviceOrder.Id).ExecuteDeleteAsync();
            var serviceIds = new[] { _alignment.Id, _oilChange.Id, _removedService.Id };
            await db.CatalogServices.Where(s => serviceIds.Contains(s.Id)).ExecuteDeleteAsync();
            var partIds = new[] { _oil.Id, _filter.Id, _inactivePart.Id };
            await db.PartsConsumables.Where(p => partIds.Contains(p.Id)).ExecuteDeleteAsync();
            await db.Vehicles.Where(v => v.Id == _vehicle.Id).ExecuteDeleteAsync();
            await db.Customers.Where(c => c.Id == _customer.Id).ExecuteDeleteAsync();
            await db.Users.Where(u => u.Id == _mechanicUser.Id || u.Id == _attendantUser.Id).ExecuteDeleteAsync();
        }

        _mechanic.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Put_AsMechanic_LinksTheDiagnosisAndItsItemsToTheServiceOrder()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, new
        {
            diagnosis = "  Desgaste irregular dos pneus e óleo vencido.  ",
            services = new[] { new { catalogServiceId = _alignment.Id, quantity = 2 } },
            parts = new[] { new { partConsumableId = _oil.Id, quantity = 3.5m } }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(_serviceOrder.Id, json.GetProperty("serviceOrderId").GetGuid());
        Assert.Equal("Received", json.GetProperty("status").GetString());
        Assert.Equal("Desgaste irregular dos pneus e óleo vencido.", json.GetProperty("diagnosis").GetString());

        var service = Assert.Single(json.GetProperty("services").EnumerateArray());
        Assert.Equal(_alignment.Id, service.GetProperty("catalogServiceId").GetGuid());
        Assert.Equal(_alignment.Name, service.GetProperty("name").GetString());
        Assert.Equal(2, service.GetProperty("quantity").GetInt32());
        Assert.Equal(120.50m, service.GetProperty("unitPrice").GetDecimal());

        var part = Assert.Single(json.GetProperty("parts").EnumerateArray());
        Assert.Equal(_oil.Id, part.GetProperty("partConsumableId").GetGuid());
        Assert.Equal(_oil.Code, part.GetProperty("code").GetString());
        Assert.Equal("Óleo 5W30", part.GetProperty("name").GetString());
        Assert.Equal("Consumable", part.GetProperty("type").GetString());
        Assert.Equal(3.5m, part.GetProperty("quantity").GetDecimal());
        Assert.Equal(45.90m, part.GetProperty("unitPrice").GetDecimal());

        await using var db = _fixture.CreateContext();
        var stored = await db.ServiceOrders.AsNoTracking()
            .Include(s => s.Services).Include(s => s.Parts)
            .SingleAsync(s => s.Id == _serviceOrder.Id);
        Assert.Equal("Desgaste irregular dos pneus e óleo vencido.", stored.Diagnosis);
        Assert.Equal(_alignment.Id, Assert.Single(stored.Services).CatalogServiceId);
        Assert.Equal(_oil.Id, Assert.Single(stored.Parts).PartConsumableId);
    }

    [Fact]
    public async Task Put_DoesNotStartAnyRepair()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, Body(_alignment.Id));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var db = _fixture.CreateContext();
        var stored = await db.ServiceOrders.AsNoTracking()
            .Include(s => s.Services).Include(s => s.Parts)
            .SingleAsync(s => s.Id == _serviceOrder.Id);
        Assert.Equal(ServiceOrderStatusEnum.Received, stored.Status);
        Assert.All(stored.Services, item => Assert.Null(item.QuoteId));
        Assert.All(stored.Parts, item => Assert.Null(item.QuoteId));
    }

    [Fact]
    public async Task Get_AsAnyRole_ShowsEachItemAlongsideTheDiagnosis()
    {
        using (var put = await _mechanic.PutAsJsonAsync(Url, new
        {
            diagnosis = "Revisão completa.",
            services = new[]
            {
                new { catalogServiceId = _oilChange.Id, quantity = 1 },
                new { catalogServiceId = _alignment.Id, quantity = 1 }
            },
            parts = new[]
            {
                new { partConsumableId = _oil.Id, quantity = 4m },
                new { partConsumableId = _filter.Id, quantity = 1m }
            }
        }))
        {
            Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        }

        foreach (var role in Enum.GetValues<UserRoleEnum>())
        {
            using var client = _factory.CreateAuthenticatedClient(role);
            using var response = await client.GetAsync(Url);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Revisão completa.", json.GetProperty("diagnosis").GetString());
            Assert.Equal(
                new[] { _alignment.Id, _oilChange.Id },
                json.GetProperty("services").EnumerateArray().Select(s => s.GetProperty("catalogServiceId").GetGuid()));
            Assert.Equal(
                new[] { _filter.Id, _oil.Id },
                json.GetProperty("parts").EnumerateArray().Select(p => p.GetProperty("partConsumableId").GetGuid()));
        }
    }

    [Fact]
    public async Task Get_WithoutDiagnosis_ReturnsNullDiagnosisAndNoItems()
    {
        using var response = await _mechanic.GetAsync(Url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, json.GetProperty("diagnosis").ValueKind);
        Assert.Empty(json.GetProperty("services").EnumerateArray());
        Assert.Empty(json.GetProperty("parts").EnumerateArray());
    }

    [Fact]
    public async Task Put_ForANonexistentServiceOrder_ReturnsNotFoundAndRecordsNothing()
    {
        var unknownId = Guid.NewGuid();

        using var put = await _mechanic.PutAsJsonAsync($"/api/service-orders/{unknownId}/diagnosis", Body(_alignment.Id));
        using var get = await _mechanic.GetAsync($"/api/service-orders/{unknownId}/diagnosis");

        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        var problem = await put.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Ordem de serviço não encontrada", problem!.Title);

        await using var db = _fixture.CreateContext();
        Assert.False(await db.Set<ServiceOrderServiceItem>().AnyAsync(i => i.ServiceOrderId == unknownId));
    }

    [Fact]
    public async Task Put_WithANonexistentService_ReturnsBadRequestAndRecordsNothing()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, Body(Guid.NewGuid()));

        await AssertRejectedAsync(response, HttpStatusCode.BadRequest, "Services[0].CatalogServiceId: o serviço informado não existe.");
    }

    [Fact]
    public async Task Put_WithANonexistentPart_ReturnsBadRequestAndRecordsNothing()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, new
        {
            diagnosis = "Óleo.",
            parts = new[] { new { partConsumableId = _oil.Id, quantity = 1m }, new { partConsumableId = Guid.NewGuid(), quantity = 1m } }
        });

        await AssertRejectedAsync(response, HttpStatusCode.BadRequest, "Parts[1].PartConsumableId: a peça ou insumo informada não existe.");
    }

    [Fact]
    public async Task Put_WithARemovedService_ReturnsBadRequestAndRecordsNothing()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, Body(_removedService.Id));

        await AssertRejectedAsync(response, HttpStatusCode.BadRequest, "O serviço informado no diagnóstico está inativo.");
    }

    [Fact]
    public async Task Put_WithAnInactivePart_ReturnsBadRequestAndRecordsNothing()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, new
        {
            diagnosis = "Peça.",
            parts = new[] { new { partConsumableId = _inactivePart.Id, quantity = 1m } }
        });

        await AssertRejectedAsync(response, HttpStatusCode.BadRequest, "A peça ou insumo informada no diagnóstico está inativa.");
    }

    [Fact]
    public async Task Put_WithTheSameServiceTwice_ReturnsBadRequestAndRecordsNothing()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, new
        {
            diagnosis = "Pneus.",
            services = new[] { new { catalogServiceId = _alignment.Id, quantity = 1 }, new { catalogServiceId = _alignment.Id, quantity = 1 } }
        });

        await AssertRejectedAsync(response, HttpStatusCode.BadRequest, "O mesmo serviço foi informado mais de uma vez no diagnóstico.");
    }

    [Fact]
    public async Task Put_WithoutItems_ReturnsBadRequestAndRecordsNothing()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, new { diagnosis = "Nada encontrado." });

        await AssertRejectedAsync(response, HttpStatusCode.BadRequest, "O diagnóstico deve ter pelo menos um serviço ou uma peça ou insumo.");
    }

    [Fact]
    public async Task Put_WithZeroQuantity_ReturnsBadRequestAndRecordsNothing()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, Body(_alignment.Id, quantity: 0));

        await AssertRejectedAsync(response, HttpStatusCode.BadRequest, "A quantidade do serviço deve ser um número inteiro entre 1 e 32767.");
    }

    [Fact]
    public async Task Put_WithTooLongDiagnosis_ReturnsBadRequestAndRecordsNothing()
    {
        using var response = await _mechanic.PutAsJsonAsync(Url, Body(_alignment.Id, new string('a', ServiceOrder.DiagnosisMaxLength + 1)));

        await AssertRejectedAsync(response, HttpStatusCode.BadRequest, "O diagnóstico deve ter no máximo 4000 caracteres.");
    }

    [Theory]
    [InlineData("""{ "services": [ { "catalogServiceId": "00000000-0000-0000-0000-000000000001", "quantity": 1 } ] }""", "Diagnosis")]
    [InlineData("""{ "diagnosis": "Pneus.", "services": [ { "quantity": 1 } ] }""", "Services[0].CatalogServiceId")]
    [InlineData("""{ "diagnosis": "Pneus.", "parts": [ { "partConsumableId": "00000000-0000-0000-0000-000000000001" } ] }""", "Parts[0].Quantity")]
    public async Task Put_WithMissingRequiredField_ReturnsValidationProblem(string body, string field)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        using var response = await _mechanic.PutAsync(Url, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(problem!.Errors.Keys, key => key.Equals(field, StringComparison.OrdinalIgnoreCase));
        await AssertNoDiagnosisAsync();
    }

    [Fact]
    public async Task Put_Again_ReplacesThePreviousDiagnosisAndItems()
    {
        using (var first = await _mechanic.PutAsJsonAsync(Url, Body(_alignment.Id, "Primeira avaliação.")))
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        using var second = await _mechanic.PutAsJsonAsync(Url, Body(_oilChange.Id, "Avaliação revisada."));

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        await using var db = _fixture.CreateContext();
        var stored = await db.ServiceOrders.AsNoTracking().Include(s => s.Services).SingleAsync(s => s.Id == _serviceOrder.Id);
        Assert.Equal("Avaliação revisada.", stored.Diagnosis);
        Assert.Equal(_oilChange.Id, Assert.Single(stored.Services).CatalogServiceId);
    }

    [Fact]
    public async Task Get_KeepsThePriceOfTheDiagnosisAfterTheCatalogPriceChanges()
    {
        using (var put = await _mechanic.PutAsJsonAsync(Url, Body(_alignment.Id)))
            Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        await using (var db = _fixture.CreateContext())
        {
            await db.CatalogServices.Where(s => s.Id == _alignment.Id)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.Price, new Money(999m)));
        }

        var json = await (await _mechanic.GetAsync(Url)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(120.50m, json.GetProperty("services")[0].GetProperty("unitPrice").GetDecimal());
    }

    [Theory]
    [InlineData(ServiceOrderStatusEnum.AwaitingApproval)]
    [InlineData(ServiceOrderStatusEnum.InProgress)]
    [InlineData(ServiceOrderStatusEnum.Delivered)]
    public async Task Put_AfterTheDiagnosisStage_ReturnsConflictAndKeepsTheOrderUnchanged(ServiceOrderStatusEnum status)
    {
        await SetStatusAsync(status);

        using var response = await _mechanic.PutAsJsonAsync(Url, Body(_alignment.Id));

        await AssertRejectedAsync(
            response,
            HttpStatusCode.Conflict,
            "O diagnóstico só pode ser registrado com a ordem de serviço recebida ou em diagnóstico e antes do orçamento.");
    }

    [Fact]
    public async Task Put_UnderDiagnosis_IsAccepted()
    {
        await SetStatusAsync(ServiceOrderStatusEnum.UnderDiagnosis);

        using var response = await _mechanic.PutAsJsonAsync(Url, Body(_alignment.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Put_AsManager_IsAccepted()
    {
        using var manager = _factory.CreateAuthenticatedClient(UserRoleEnum.Manager);

        using var response = await manager.PutAsJsonAsync(Url, Body(_alignment.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Put_AsAttendant_ReturnsForbiddenBeforeValidating()
    {
        using var attendant = _factory.CreateAuthenticatedClient(_attendantUser);

        using var response = await attendant.PutAsJsonAsync(Url, new { });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertNoDiagnosisAsync();
    }

    [Fact]
    public async Task WithoutToken_ReturnsUnauthorized()
    {
        using var anonymous = _factory.CreateClient();

        using var put = await anonymous.PutAsJsonAsync(Url, Body(_alignment.Id));
        using var get = await anonymous.GetAsync(Url);

        Assert.Equal(HttpStatusCode.Unauthorized, put.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        await AssertNoDiagnosisAsync();
    }

    // Each request replaces the whole diagnosis. The order lock makes them run one after the other,
    // so the stored diagnosis is always exactly one of the requests, never a mix of two
    [Fact]
    public async Task Put_SimultaneousRequests_KeepExactlyOneCompleteDiagnosis()
    {
        var candidates = new[] { (_alignment.Id, _oil.Id), (_oilChange.Id, _filter.Id) };
        var requests = Enumerable.Range(0, 10).Select(index =>
        {
            var (serviceId, partId) = candidates[index % 2];
            return _mechanic.PutAsJsonAsync(Url, new
            {
                diagnosis = $"Avaliação {index}",
                services = new[] { new { catalogServiceId = serviceId, quantity = 1 } },
                parts = new[] { new { partConsumableId = partId, quantity = 1m } }
            });
        }).ToList();

        var responses = await Task.WhenAll(requests);

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        foreach (var response in responses)
            response.Dispose();

        await using var db = _fixture.CreateContext();
        var stored = await db.ServiceOrders.AsNoTracking()
            .Include(s => s.Services).Include(s => s.Parts)
            .SingleAsync(s => s.Id == _serviceOrder.Id);
        var service = Assert.Single(stored.Services);
        var part = Assert.Single(stored.Parts);
        Assert.Contains((service.CatalogServiceId, part.PartConsumableId), candidates);
        var index = int.Parse(stored.Diagnosis!.Split(' ')[1], CultureInfo.InvariantCulture);
        Assert.Equal(candidates[index % 2], (service.CatalogServiceId, part.PartConsumableId));
    }

    private async Task AssertRejectedAsync(HttpResponseMessage response, HttpStatusCode status, string detail)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(detail, problem!.Detail);
        await AssertNoDiagnosisAsync();
    }

    private async Task AssertNoDiagnosisAsync()
    {
        await using var db = _fixture.CreateContext();
        var stored = await db.ServiceOrders.AsNoTracking()
            .Include(s => s.Services).Include(s => s.Parts)
            .SingleAsync(s => s.Id == _serviceOrder.Id);
        Assert.Null(stored.Diagnosis);
        Assert.Empty(stored.Services);
        Assert.Empty(stored.Parts);
    }

    private async Task SetStatusAsync(ServiceOrderStatusEnum status)
    {
        await using var db = _fixture.CreateContext();
        await db.ServiceOrders.Where(s => s.Id == _serviceOrder.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(s => s.Status, status));
    }

    private static object Body(Guid catalogServiceId, string diagnosis = "Pneus desalinhados.", int quantity = 1) => new
    {
        diagnosis,
        services = new[] { new { catalogServiceId, quantity } }
    };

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

    private static int CheckDigit(string digits, int[] weights)
    {
        var remainder = digits.Select((digit, index) => (digit - '0') * weights[index]).Sum() % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
