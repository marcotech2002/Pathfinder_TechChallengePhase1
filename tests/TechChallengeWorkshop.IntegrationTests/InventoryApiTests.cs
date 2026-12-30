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
using TechChallengeWorkshop.Interface.Contracts.Inventory;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class InventoryApiTests : IAsyncLifetime
{
    private const string Url = "/api/inventory";
    private const string TestDatabase = "techchallenge_workshop_tests";

    // Selects the balance of one item in the raw SQL statements. {0} is the item code
    private const string OfItem = " WHERE part_consumable_id = (SELECT id FROM parts_consumables WHERE code = {0})";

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

    public InventoryApiTests(MySqlIntegrationFixture fixture)
    {
        // These tests write balances directly, so they refuse to run against any other database
        using (var db = fixture.CreateContext())
        {
            Assert.Equal(TestDatabase, db.Database.GetDbConnection().Database);
        }

        _fixture = fixture;
        _factory = new ApiFactory(fixture.ConnectionString);
        _manager = _factory.CreateAuthenticatedClient(UserRoleEnum.Manager);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using (var db = _fixture.CreateContext())
        {
            // Balances first: the foreign key does not let an item with a balance be deleted
            var ownItemIds = db.PartsConsumables.Where(item => item.Code.StartsWith(_prefix)).Select(item => item.Id);
            await db.InventoryBalances
                .Where(balance => ownItemIds.Contains(balance.PartConsumableId))
                .ExecuteDeleteAsync();
            await db.PartsConsumables.Where(item => item.Code.StartsWith(_prefix)).ExecuteDeleteAsync();
        }

        _manager.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Requests_WithoutToken_ReturnUnauthorized()
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, 8m);
        using var anonymous = _factory.CreateClient();

        using var list = await anonymous.GetAsync(Url);
        using var get = await anonymous.GetAsync($"{Url}/{item.Id}");
        using var put = await PutMinimumAsync(anonymous, item.Id, 1m);

        Assert.All(
            [list, get, put],
            response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
        Assert.Equal(8m, (await GetBalanceAsync(item.Id)).MinimumStock);
    }

    [Theory]
    [InlineData(UserRoleEnum.Attendant)]
    [InlineData(UserRoleEnum.Mechanic)]
    public async Task NonManagerProfiles_CanReadButCannotChangeTheMinimum(UserRoleEnum role)
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, 8m);
        using var client = _factory.CreateAuthenticatedClient(role);

        using var list = await client.GetAsync(Url);
        var retrieved = await client.GetFromJsonAsync<InventoryBalanceResponse>($"{Url}/{item.Id}", Json);
        using var put = await PutMinimumAsync(client, item.Id, 1m);

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(Expected(item, 10m, 4m, 6m, 8m, isBelowMinimum: true), retrieved);
        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
        Assert.Equal(8m, (await GetBalanceAsync(item.Id)).MinimumStock);
    }

    [Theory]
    [InlineData("6.001", true)]
    [InlineData("6", false)]
    [InlineData("5.999", false)]
    public async Task Get_AlertsOnlyWhenTheAvailableQuantityIsBelowTheMinimum(string minimumText, bool expectedAlert)
    {
        var minimum = decimal.Parse(minimumText, CultureInfo.InvariantCulture);
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, minimum);

        Assert.Equal(Expected(item, 10m, 4m, 6m, minimum, expectedAlert), await GetBalanceAsync(item.Id));
    }

    [Fact]
    public async Task Get_ReturnsTheContractFields()
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10.5m, 4.125m, 8m);

        var body = await _manager.GetFromJsonAsync<JsonElement>($"{Url}/{item.Id}");

        Assert.Equal(item.Id, body.GetProperty("partConsumableId").GetGuid());
        Assert.Equal(item.Code, body.GetProperty("code").GetString());
        Assert.Equal("Part", body.GetProperty("type").GetString());
        Assert.Equal(10.5m, body.GetProperty("physicalQuantity").GetDecimal());
        Assert.Equal(4.125m, body.GetProperty("reservedQuantity").GetDecimal());
        Assert.Equal(6.375m, body.GetProperty("availableQuantity").GetDecimal());
        Assert.Equal(8m, body.GetProperty("minimumStock").GetDecimal());
        Assert.True(body.GetProperty("isBelowMinimum").GetBoolean());
    }

    [Fact]
    public async Task Get_WithoutInventoryRecord_ReturnsZerosAndDoesNotCreateIt()
    {
        var item = await AddItemAsync("A");

        Assert.Equal(Expected(item, 0m, 0m, 0m, 0m, isBelowMinimum: false), await GetBalanceAsync(item.Id));
        Assert.Equal(0, await CountBalancesAsync(item.Id));
    }

    [Fact]
    public async Task InactiveItem_KeepsItsBalanceAvailableForViewing()
    {
        var item = await AddItemAsync("A", active: false);
        await AddBalanceAsync(item, 3m, 1m, 5m);

        var expected = Expected(item, 3m, 1m, 2m, 5m, isBelowMinimum: true);
        Assert.False(expected.IsActive);
        Assert.Equal(expected, await GetBalanceAsync(item.Id));
        Assert.Equal(expected, Assert.Single(await GetOwnBalancesAsync()));
    }

    [Fact]
    public async Task GetAll_ReturnsEveryItemOrderedByNameWithItsOwnBalance()
    {
        // Created out of order, so the result proves both the ordering and the matching
        var third = await AddItemAsync("C", active: false);
        var first = await AddItemAsync("A");
        var withoutRecord = await AddItemAsync("B");
        await AddBalanceAsync(third, 9m, 0m, 1m);
        await AddBalanceAsync(first, 5m, 5m, 1m);

        Assert.Equal(
            [
                Expected(first, 5m, 5m, 0m, 1m, isBelowMinimum: true),
                Expected(withoutRecord, 0m, 0m, 0m, 0m, isBelowMinimum: false),
                Expected(third, 9m, 0m, 9m, 1m, isBelowMinimum: false)
            ],
            await GetOwnBalancesAsync());
    }

    [Fact]
    public async Task PutMinimumStock_WithoutInventoryRecord_CreatesASingleOne()
    {
        var item = await AddItemAsync("A");

        using var first = await PutMinimumAsync(_manager, item.Id, 2.5m);
        using var second = await PutMinimumAsync(_manager, item.Id, 3.125m);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(
            Expected(item, 0m, 0m, 0m, 2.5m, isBelowMinimum: true),
            await first.Content.ReadFromJsonAsync<InventoryBalanceResponse>(Json));
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        // A separate request reads the database again, so an update that was not saved would fail here
        Assert.Equal(Expected(item, 0m, 0m, 0m, 3.125m, isBelowMinimum: true), await GetBalanceAsync(item.Id));
        Assert.Equal(1, await CountBalancesAsync(item.Id));
    }

    [Fact]
    public async Task PutMinimumStock_WithInventoryRecord_KeepsTheBalancesAndUpdatesTheAlert()
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, 8m);

        using var response = await PutMinimumAsync(_manager, item.Id, 6m);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var expected = Expected(item, 10m, 4m, 6m, 6m, isBelowMinimum: false);
        Assert.Equal(expected, await response.Content.ReadFromJsonAsync<InventoryBalanceResponse>(Json));
        Assert.Equal(expected, await GetBalanceAsync(item.Id));
    }

    [Fact]
    public async Task PutMinimumStock_AtTheLimits_IsAccepted()
    {
        var item = await AddItemAsync("A");

        using var maximum = await PutMinimumAsync(_manager, item.Id, Quantity.MaxValue);
        Assert.Equal(HttpStatusCode.OK, maximum.StatusCode);
        Assert.Equal(Quantity.MaxValue, (await GetBalanceAsync(item.Id)).MinimumStock);

        using var zero = await PutMinimumAsync(_manager, item.Id, 0m);
        Assert.Equal(HttpStatusCode.OK, zero.StatusCode);
        Assert.Equal(0m, (await GetBalanceAsync(item.Id)).MinimumStock);
    }

    [Fact]
    public async Task PutMinimumStock_OnAnInactiveItem_IsAcceptedAndDoesNotReactivateIt()
    {
        var item = await AddItemAsync("A", active: false);

        using var response = await PutMinimumAsync(_manager, item.Id, 2m);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var balance = await GetBalanceAsync(item.Id);
        Assert.Equal(2m, balance.MinimumStock);
        Assert.False(balance.IsActive);
    }

    // A null value sends the request without the field
    [Theory]
    [InlineData(null)]
    [InlineData("-0.001")]
    [InlineData("1.0001")]
    [InlineData("10000000")]
    public async Task PutMinimumStock_WithInvalidValue_ReturnsBadRequestAndKeepsTheData(string? value)
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, 8m);
        var body = new Dictionary<string, decimal>();
        if (value is not null)
            body["minimumStock"] = decimal.Parse(value, CultureInfo.InvariantCulture);

        using var response = await _manager.PutAsJsonAsync($"{Url}/{item.Id}/minimum-stock", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal("MinimumStock", Assert.Single(problem!.Errors).Key);
        Assert.Equal(8m, (await GetBalanceAsync(item.Id)).MinimumStock);
    }

    [Fact]
    public async Task UnknownItem_ReturnsNotFoundForGetAndPut()
    {
        var id = Guid.NewGuid();

        using var get = await _manager.GetAsync($"{Url}/{id}");
        using var put = await PutMinimumAsync(_manager, id, 1m);

        foreach (var response in new[] { get, put })
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal(StatusCodes.Status404NotFound, problem?.Status);
            Assert.Equal("Peça ou insumo não encontrado", problem?.Title);
        }

        Assert.Equal(0, await CountBalancesAsync(id));
    }

    [Fact]
    public async Task AvailableQuantity_IsRecalculatedByTheDatabase()
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, 5m);

        // Raw SQL bypasses the entity, so only the generated column can produce the new value
        await using var db = _fixture.CreateContext();
        var affected = await db.Database.ExecuteSqlRawAsync(
            "UPDATE inventory_balances SET physical_quantity = 7.5, reserved_quantity = 3.125" + OfItem, item.Code);

        Assert.Equal(1, affected);
        Assert.Equal(Expected(item, 7.5m, 3.125m, 4.375m, 5m, isBelowMinimum: true), await GetBalanceAsync(item.Id));
        var stored = await db.InventoryBalances.AsNoTracking().SingleAsync(b => b.PartConsumableId == item.Id);
        Assert.Equal(new Quantity(4.375m), stored.AvailableQuantity);
    }

    [Fact]
    public async Task AvailableQuantity_CannotBeWrittenDirectly()
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, 0m);
        await using var db = _fixture.CreateContext();

        var exception = await Assert.ThrowsAnyAsync<DbException>(() => db.Database.ExecuteSqlRawAsync(
            "UPDATE inventory_balances SET available_quantity = 99" + OfItem, item.Code));

        Assert.Contains("available_quantity", exception.Message);
        Assert.Equal(6m, (await GetBalanceAsync(item.Id)).AvailableQuantity);
    }

    // Raw SQL, because the domain does not allow these values to reach the database.
    // A negative physical quantity breaks more than one CHECK, so only the common prefix is expected
    [Theory]
    [InlineData("physical_quantity = -0.001, reserved_quantity = 0", "CK_InventoryBalances_")]
    [InlineData("reserved_quantity = -0.001", "CK_InventoryBalances_ReservedQuantity")]
    [InlineData("minimum_stock = -0.001", "CK_InventoryBalances_MinimumStock")]
    [InlineData("reserved_quantity = 10.001", "CK_InventoryBalances_ReservedNotAbovePhysical")]
    public async Task Table_RejectsInvalidQuantitiesThroughTheCheckConstraints(string assignment, string constraint)
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, 8m);
        await using var db = _fixture.CreateContext();
        var sql = string.Concat("UPDATE inventory_balances SET ", assignment, OfItem);

        var exception = await Assert.ThrowsAnyAsync<DbException>(
            () => db.Database.ExecuteSqlRawAsync(sql, item.Code));

        Assert.Contains(constraint, exception.Message);
        Assert.Equal(Expected(item, 10m, 4m, 6m, 8m, isBelowMinimum: true), await GetBalanceAsync(item.Id));
    }

    [Fact]
    public async Task Table_RejectsASecondBalanceForTheSameItemThroughTheUniqueIndex()
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, 8m);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => AddBalanceAsync(item, 1m, 0m, 0m));

        Assert.Contains("UX_InventoryBalances_PartConsumableId", exception.InnerException?.Message);
        Assert.Equal(1, await CountBalancesAsync(item.Id));
    }

    [Fact]
    public async Task Table_RejectsABalanceOfAnUnknownItemThroughTheForeignKey()
    {
        await using var db = _fixture.CreateContext();
        db.InventoryBalances.Add(InventoryBalance.Empty(Guid.NewGuid()));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Contains(
            "fk_inventory_balances_parts_consumables_part_consumable_id", exception.InnerException?.Message);
    }

    [Fact]
    public async Task Table_DoesNotLetAnItemWithABalanceBeDeleted()
    {
        var item = await AddItemAsync("A");
        await AddBalanceAsync(item, 10m, 4m, 8m);
        await using var db = _fixture.CreateContext();

        var exception = await Assert.ThrowsAnyAsync<DbException>(
            () => db.PartsConsumables.Where(i => i.Code == item.Code).ExecuteDeleteAsync());

        Assert.Contains("fk_inventory_balances_parts_consumables_part_consumable_id", exception.Message);
        Assert.Equal(1, await CountBalancesAsync(item.Id));
    }

    private static InventoryBalanceResponse Expected(
        PartConsumable item,
        decimal physical,
        decimal reserved,
        decimal available,
        decimal minimum,
        bool isBelowMinimum) =>
        new(item.Id, item.Code, item.Name, item.Type, item.IsActive,
            physical, reserved, available, minimum, isBelowMinimum);

    private async Task<PartConsumable> AddItemAsync(string suffix, bool active = true)
    {
        var item = new PartConsumable(
            $"{_prefix}-{suffix}", $"{_prefix} {suffix}", null, PartConsumableTypeEnum.Part, new Money(35.90m));
        if (!active)
            item.Deactivate();

        await using var db = _fixture.CreateContext();
        db.PartsConsumables.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    // No endpoint changes the physical or reserved quantities yet, so the tests write them directly
    private async Task AddBalanceAsync(PartConsumable item, decimal physical, decimal reserved, decimal minimum)
    {
        await using var db = _fixture.CreateContext();
        db.InventoryBalances.Add(new InventoryBalance(item.Id, new(physical), new(reserved), new(minimum)));
        await db.SaveChangesAsync();
    }

    private async Task<int> CountBalancesAsync(Guid itemId)
    {
        await using var db = _fixture.CreateContext();
        return await db.InventoryBalances.CountAsync(balance => balance.PartConsumableId == itemId);
    }

    private static Task<HttpResponseMessage> PutMinimumAsync(HttpClient client, Guid itemId, decimal minimumStock) =>
        client.PutAsJsonAsync($"{Url}/{itemId}/minimum-stock", new { minimumStock });

    private async Task<InventoryBalanceResponse> GetBalanceAsync(Guid itemId) =>
        (await _manager.GetFromJsonAsync<InventoryBalanceResponse>($"{Url}/{itemId}", Json))!;

    // The listing returns every item, which may include records of other tests
    private async Task<InventoryBalanceResponse[]> GetOwnBalancesAsync()
    {
        var balances = await _manager.GetFromJsonAsync<InventoryBalanceResponse[]>(Url, Json);

        return balances!
            .Where(balance => balance.Code.StartsWith(_prefix, StringComparison.Ordinal))
            .ToArray();
    }
}
