using System.Data.Common;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Interface.Contracts.PartsConsumables;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class PartsConsumablesApiTests : IAsyncLifetime
{
    private const string Url = "/api/parts-consumables";

    // The API writes enums as text
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // Starts every code and name of this test, so it only sees and removes its own records
    private readonly string _prefix = $"IT{Guid.NewGuid():N}"[..14].ToUpperInvariant();
    private readonly MySqlIntegrationFixture _fixture;
    private readonly ApiFactory _factory;
    private readonly HttpClient _manager;

    public PartsConsumablesApiTests(MySqlIntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture.ConnectionString);
        _manager = _factory.CreateAuthenticatedClient(UserRoleEnum.Manager);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using (var db = _fixture.CreateContext())
        {
            await OwnItems(db).ExecuteDeleteAsync();
        }

        _manager.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Requests_WithoutToken_ReturnUnauthorized()
    {
        var created = await CreateItemAsync("A");
        using var anonymous = _factory.CreateClient();

        using var list = await anonymous.GetAsync(Url);
        using var get = await anonymous.GetAsync($"{Url}/{created.Id}");
        using var post = await anonymous.PostAsJsonAsync(Url, Body("B"));
        using var put = await anonymous.PutAsJsonAsync($"{Url}/{created.Id}", Body("A", price: 1m));
        using var deactivate = await anonymous.PatchAsync($"{Url}/{created.Id}/deactivate", null);

        Assert.All(
            [list, get, post, put, deactivate],
            response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
        Assert.Equal(created, Assert.Single(await GetOwnItemsAsync()));
    }

    [Theory]
    [InlineData(UserRoleEnum.Attendant)]
    [InlineData(UserRoleEnum.Mechanic)]
    public async Task NonManagerProfiles_CanReadButCannotChange(UserRoleEnum role)
    {
        var created = await CreateItemAsync("A");
        using var client = _factory.CreateAuthenticatedClient(role);

        using var list = await client.GetAsync(Url);
        var retrieved = await client.GetFromJsonAsync<PartConsumableResponse>($"{Url}/{created.Id}", Json);
        using var post = await client.PostAsJsonAsync(Url, Body("B"));
        using var put = await client.PutAsJsonAsync($"{Url}/{created.Id}", Body("A", price: 1m));
        using var deactivate = await client.PatchAsync($"{Url}/{created.Id}/deactivate", null);

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(created, retrieved);
        Assert.All(
            [post, put, deactivate],
            response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
        Assert.Equal(created, Assert.Single(await GetOwnItemsAsync()));
    }

    [Theory]
    [InlineData(PartConsumableTypeEnum.Part, "Part")]
    [InlineData(PartConsumableTypeEnum.Consumable, "Consumable")]
    public async Task Post_WithValidData_ReturnsCreatedAndCanBeRetrievedByLocation(
        PartConsumableTypeEnum type, string typeText)
    {
        using var response = await _manager.PostAsJsonAsync(Url, new
        {
            code = $"  {_prefix.ToLowerInvariant()}-a ",
            name = $"  {_prefix} Filtro de óleo ",
            description = "Rosca 3/4",
            type = typeText,
            price = 35.90m
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadItemAsync(response);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(
            new PartConsumableResponse(
                created.Id, $"{_prefix}-A", $"{_prefix} Filtro de óleo", "Rosca 3/4", type, 35.90m, true),
            created);
        Assert.EndsWith($"{Url}/{created.Id}", response.Headers.Location!.ToString());

        var retrieved = await _manager.GetFromJsonAsync<JsonElement>(response.Headers.Location);
        Assert.Equal(typeText, retrieved.GetProperty("type").GetString());
        Assert.Equal(created, retrieved.Deserialize<PartConsumableResponse>(Json));
    }

    [Fact]
    public async Task Post_AtTheLimits_ReturnsCreated()
    {
        using var maximum = await _manager.PostAsJsonAsync(Url, new
        {
            code = _prefix.PadRight(PartConsumable.CodeMaxLength, 'X'),
            name = _prefix.PadRight(PartConsumable.NameMaxLength, 'n'),
            description = new string('ç', PartConsumable.DescriptionMaxLength),
            type = "Part",
            price = Money.MaxAmount
        });
        using var minimum = await _manager.PostAsJsonAsync(
            Url, new { code = _prefix, name = _prefix, type = "Consumable", price = 0 });

        Assert.Equal(HttpStatusCode.Created, maximum.StatusCode);
        Assert.Equal(HttpStatusCode.Created, minimum.StatusCode);
        var largest = await GetItemAsync((await ReadItemAsync(maximum)).Id);
        Assert.Equal(PartConsumable.CodeMaxLength, largest.Code.Length);
        Assert.Equal(PartConsumable.NameMaxLength, largest.Name.Length);
        Assert.Equal(new string('ç', PartConsumable.DescriptionMaxLength), largest.Description);
        Assert.Equal(Money.MaxAmount, largest.Price);
        var smallest = await GetItemAsync((await ReadItemAsync(minimum)).Id);
        Assert.Equal(0m, smallest.Price);
        Assert.Null(smallest.Description);
    }

    // A null value sends the request without the field
    public static TheoryData<string, object?> InvalidFields() => new()
    {
        { "Code", null },
        { "Code", "" },
        { "Code", "   " },
        { "Code", new string('C', PartConsumable.CodeMaxLength + 1) },
        { "Name", null },
        { "Name", "   " },
        { "Name", new string('n', PartConsumable.NameMaxLength + 1) },
        { "Description", new string('d', PartConsumable.DescriptionMaxLength + 1) },
        { "Type", null },
        { "Type", 0 },
        { "Type", 99 },
        { "Price", null },
        { "Price", "-0.01" },
        { "Price", "10.999" },
        { "Price", "10000000000" }
    };

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public async Task Post_WithInvalidField_ReturnsBadRequestNamingTheField(string field, object? value)
    {
        using var response = await _manager.PostAsJsonAsync(Url, BodyWithInvalidField("A", field, value));

        await AssertBadRequestAsync(response, field);
        Assert.Empty(await GetOwnItemsAsync());
    }

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public async Task Put_WithInvalidField_ReturnsBadRequestAndKeepsTheData(string field, object? value)
    {
        var created = await CreateItemAsync("A");

        using var response = await _manager.PutAsJsonAsync(
            $"{Url}/{created.Id}", BodyWithInvalidField("A", field, value));

        await AssertBadRequestAsync(response, field);
        Assert.Equal(created, await GetItemAsync(created.Id));
    }

    [Fact]
    public async Task Post_WithUnknownTypeText_ReturnsBadRequest()
    {
        using var response = await _manager.PostAsJsonAsync(
            Url, new { code = $"{_prefix}-A", name = _prefix, type = "Ferramenta", price = 10m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Empty(await GetOwnItemsAsync());
    }

    [Fact]
    public async Task Post_WithCodeAlreadyRegisteredInAnotherFormat_ReturnsConflict()
    {
        var created = await CreateItemAsync("A");

        using var response = await _manager.PostAsJsonAsync(
            Url, new { code = $" {created.Code.ToLowerInvariant()} ", name = _prefix, type = "Part", price = 10m });

        await AssertConflictAsync(response);
        Assert.Equal(created, Assert.Single(await GetOwnItemsAsync()));
    }

    [Fact]
    public async Task Post_WithTheCodeOfAnInactiveItem_ReturnsConflict()
    {
        var created = await CreateItemAsync("A");
        await DeactivateItemAsync(created.Id);

        using var response = await _manager.PostAsJsonAsync(Url, Body("A"));

        await AssertConflictAsync(response);
    }

    [Fact]
    public async Task Put_KeepingItsOwnCode_PersistsTheChangesUnderTheSameId()
    {
        var created = await CreateItemAsync("A");

        using var response = await _manager.PutAsJsonAsync($"{Url}/{created.Id}", new
        {
            code = created.Code.ToLowerInvariant(),
            name = $"{_prefix} Óleo 5W30",
            type = "Consumable",
            price = 49.90m
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var expected = new PartConsumableResponse(
            created.Id, created.Code, $"{_prefix} Óleo 5W30", null, PartConsumableTypeEnum.Consumable, 49.90m, true);
        Assert.Equal(expected, await ReadItemAsync(response));
        // A separate request reads the database again, so an update that was not saved would fail here
        Assert.Equal(expected, await GetItemAsync(created.Id));
    }

    [Fact]
    public async Task Put_WithANewCode_ReleasesThePreviousOne()
    {
        var created = await CreateItemAsync("A");

        using var update = await _manager.PutAsJsonAsync($"{Url}/{created.Id}", Body("B"));
        using var reuse = await _manager.PostAsJsonAsync(Url, Body("A"));

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal($"{_prefix}-B", (await GetItemAsync(created.Id)).Code);
        Assert.Equal(HttpStatusCode.Created, reuse.StatusCode);
    }

    [Fact]
    public async Task Put_WithTheCodeOfAnotherItem_ReturnsConflictAndKeepsTheData()
    {
        var other = await CreateItemAsync("A");
        var created = await CreateItemAsync("B");

        using var response = await _manager.PutAsJsonAsync(
            $"{Url}/{created.Id}",
            new { code = other.Code.ToLowerInvariant(), name = _prefix, type = "Part", price = 1m });

        await AssertConflictAsync(response);
        Assert.Equal(created, await GetItemAsync(created.Id));
    }

    [Fact]
    public async Task Deactivate_KeepsTheItemAvailableForViewing()
    {
        var created = await CreateItemAsync("A");
        var active = await CreateItemAsync("B");

        using var first = await _manager.PatchAsync($"{Url}/{created.Id}/deactivate", null);
        using var second = await _manager.PatchAsync($"{Url}/{created.Id}/deactivate", null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        var inactive = created with { IsActive = false };
        Assert.Equal(inactive, await GetItemAsync(created.Id));
        Assert.Equal([inactive, active], await GetOwnItemsAsync());
    }

    [Fact]
    public async Task Put_OnAnInactiveItem_DoesNotReactivateIt()
    {
        var created = await CreateItemAsync("A");
        await DeactivateItemAsync(created.Id);

        using var response = await _manager.PutAsJsonAsync($"{Url}/{created.Id}", Body("A", price: 99m));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(created with { Price = 99m, IsActive = false }, await GetItemAsync(created.Id));
    }

    [Fact]
    public async Task GetAll_ReturnsTheItemsOrderedByName()
    {
        var third = await CreateItemAsync("C");
        var first = await CreateItemAsync("A");
        var second = await CreateItemAsync("B");

        Assert.Equal([first, second, third], await GetOwnItemsAsync());
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFoundForGetPutAndDeactivate()
    {
        var id = Guid.NewGuid();

        using var get = await _manager.GetAsync($"{Url}/{id}");
        using var put = await _manager.PutAsJsonAsync($"{Url}/{id}", Body("A"));
        using var deactivate = await _manager.PatchAsync($"{Url}/{id}/deactivate", null);

        foreach (var response in new[] { get, put, deactivate })
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal(StatusCodes.Status404NotFound, problem?.Status);
            Assert.Equal("Peça ou insumo não encontrado", problem?.Title);
        }

        Assert.Empty(await GetOwnItemsAsync());
    }

    [Fact]
    public async Task Table_RejectsDuplicateCodesThroughTheUniqueIndex()
    {
        var created = await CreateItemAsync("A");
        await using var db = _fixture.CreateContext();
        db.PartsConsumables.Add(
            new PartConsumable(created.Code, _prefix, null, PartConsumableTypeEnum.Part, new Money(1m)));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Contains("UX_PartsConsumables_Code", exception.InnerException?.Message);
    }

    [Fact]
    public async Task Table_RejectsNegativePricesThroughTheCheckConstraint()
    {
        var created = await CreateItemAsync("A");
        await using var db = _fixture.CreateContext();

        // Raw SQL, because Money does not allow a negative amount to reach the database
        var exception = await Assert.ThrowsAnyAsync<DbException>(() => db.Database.ExecuteSqlAsync(
            $"UPDATE parts_consumables SET price = -0.01 WHERE code = {created.Code}"));

        Assert.Contains("CK_PartsConsumables_Price", exception.Message);
    }

    private IQueryable<PartConsumable> OwnItems(Infrastructure.Persistence.Context.AppDbContext db) =>
        db.PartsConsumables.Where(item => item.Code.StartsWith(_prefix) || item.Name.StartsWith(_prefix));

    private object Body(string suffix, decimal price = 35.90m) => new
    {
        code = $"{_prefix}-{suffix}",
        name = $"{_prefix} {suffix}",
        description = "Teste de integração",
        type = "Part",
        price
    };

    private Dictionary<string, object> BodyWithInvalidField(string suffix, string field, object? value)
    {
        var body = new Dictionary<string, object>
        {
            ["code"] = $"{_prefix}-{suffix}",
            ["name"] = $"{_prefix} {suffix}",
            ["description"] = "Teste de integração",
            ["type"] = "Part",
            ["price"] = 35.90m
        };
        var key = field.ToLowerInvariant();

        if (value is null)
            body.Remove(key);
        else
            body[key] = field == "Price" ? decimal.Parse((string)value, CultureInfo.InvariantCulture) : value;

        return body;
    }

    private async Task<PartConsumableResponse> CreateItemAsync(string suffix)
    {
        using var response = await _manager.PostAsJsonAsync(Url, Body(suffix));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadItemAsync(response);
    }

    private async Task DeactivateItemAsync(Guid id)
    {
        using var response = await _manager.PatchAsync($"{Url}/{id}/deactivate", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private async Task<PartConsumableResponse> GetItemAsync(Guid id) =>
        (await _manager.GetFromJsonAsync<PartConsumableResponse>($"{Url}/{id}", Json))!;

    // The listing returns the whole table, which may hold records of other tests
    private async Task<PartConsumableResponse[]> GetOwnItemsAsync()
    {
        var items = await _manager.GetFromJsonAsync<PartConsumableResponse[]>(Url, Json);

        return items!
            .Where(item => item.Code.StartsWith(_prefix, StringComparison.Ordinal)
                || item.Name.StartsWith(_prefix, StringComparison.Ordinal))
            .ToArray();
    }

    private static async Task<PartConsumableResponse> ReadItemAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<PartConsumableResponse>(Json))!;

    private static async Task AssertBadRequestAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal(field, Assert.Single(problem!.Errors).Key);
    }

    private static async Task AssertConflictAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Já existe uma peça ou insumo com este código.", problem?.Detail);
    }
}
