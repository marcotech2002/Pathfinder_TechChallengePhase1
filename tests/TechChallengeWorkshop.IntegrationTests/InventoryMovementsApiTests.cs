using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Infrastructure.Persistence;
using TechChallengeWorkshop.Interface.Contracts.Inventory;

namespace TechChallengeWorkshop.IntegrationTests;

// The fixture and ApiFactory only accept the dedicated test database (TestDatabaseGuard)
[Collection(MySqlIntegrationCollection.Name)]
public sealed class InventoryMovementsApiTests : IAsyncLifetime
{
    // The API writes enums as text
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // The responsible user is a foreign key, so these users exist in the database
    private readonly User _managerUser = NewUser(UserRoleEnum.Manager);
    private readonly User _mechanicUser = NewUser(UserRoleEnum.Mechanic);
    private readonly User _attendantUser = NewUser(UserRoleEnum.Attendant);
    private readonly PartConsumable _item = NewItem();
    private readonly PartConsumable _inactiveItem = NewItem();
    private readonly MySqlIntegrationFixture _fixture;
    private readonly ApiFactory _factory;
    private readonly HttpClient _manager;

    public InventoryMovementsApiTests(MySqlIntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture.ConnectionString);
        _manager = _factory.CreateAuthenticatedClient(_managerUser);
        _inactiveItem.Deactivate();
    }

    public async Task InitializeAsync()
    {
        await using var db = _fixture.CreateContext();
        db.AddRange(_managerUser, _mechanicUser, _attendantUser, _item, _inactiveItem);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        Guid[] items = [_item.Id, _inactiveItem.Id];
        Guid[] users = [_managerUser.Id, _mechanicUser.Id, _attendantUser.Id];

        await using (var db = _fixture.CreateContext())
        {
            // History and balances first: the foreign keys protect the items and the users
            await db.InventoryMovements.Where(m => items.Contains(m.PartConsumableId)).ExecuteDeleteAsync();
            await db.InventoryBalances.Where(b => items.Contains(b.PartConsumableId)).ExecuteDeleteAsync();
            await db.PartsConsumables.Where(i => items.Contains(i.Id)).ExecuteDeleteAsync();
            await db.Users.Where(u => users.Contains(u.Id)).ExecuteDeleteAsync();
        }

        _manager.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Requests_WithoutToken_ReturnUnauthorized()
    {
        using var anonymous = _factory.CreateClient();

        using var movement = await PostMovementAsync(anonymous, _item, "Entry", 1m);
        using var writeOff = await PostWriteOffAsync(anonymous, _item, 1m);
        using var history = await anonymous.GetAsync(MovementsUrl(_item));

        Assert.All(
            [movement, writeOff, history],
            response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
        await AssertStoredAsync(_item, null, movements: 0);
    }

    [Fact]
    public async Task Mechanic_CanWriteOffAndReadButCannotRegisterMovements()
    {
        await AddBalanceAsync(10m, 4m);
        using var mechanic = _factory.CreateAuthenticatedClient(_mechanicUser);

        using var movement = await PostMovementAsync(mechanic, _item, "Entry", 1m);
        using var writeOff = await PostWriteOffAsync(mechanic, _item, 1m);
        using var history = await mechanic.GetAsync(MovementsUrl(_item));

        Assert.Equal(HttpStatusCode.Forbidden, movement.StatusCode);
        Assert.Equal(HttpStatusCode.Created, writeOff.StatusCode);
        Assert.Equal(_mechanicUser.Id, (await ReadAsync(writeOff)).Movement.ResponsibleId);
        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
    }

    [Fact]
    public async Task Attendant_CanOnlyRead()
    {
        await AddBalanceAsync(10m, 4m);
        using var attendant = _factory.CreateAuthenticatedClient(_attendantUser);

        using var movement = await PostMovementAsync(attendant, _item, "Exit", 1m);
        using var writeOff = await PostWriteOffAsync(attendant, _item, 1m);
        using var history = await attendant.GetAsync(MovementsUrl(_item));

        Assert.Equal(HttpStatusCode.Forbidden, movement.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, writeOff.StatusCode);
        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
        await AssertStoredAsync(_item, (10m, 4m, 6m), movements: 0);
    }

    [Fact]
    public async Task FirstEntry_CreatesTheBalanceAndRecordsDateAndResponsible()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);

        using var response = await PostMovementAsync(_manager, _item, "Entry", 5.125m, "  NF 1234 ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith(MovementsUrl(_item), response.Headers.Location!.ToString());
        var recorded = await ReadAsync(response);
        Assert.Equal(
            new InventoryMovementResponse(
                recorded.Movement.Id, _item.Id, InventoryMovementTypeEnum.Entry, 5.125m,
                recorded.Movement.OccurredAt, _managerUser.Id, "NF 1234"),
            recorded.Movement);
        Assert.InRange(recorded.Movement.OccurredAt, before, DateTime.UtcNow.AddSeconds(1));
        Assert.Equal((5.125m, 0m, 5.125m), Quantities(recorded.Balance));

        // Separate requests read the database again
        Assert.Equal(recorded.Movement, Assert.Single(await GetHistoryAsync(_item)));
        Assert.Equal(recorded.Balance, await _manager.GetFromJsonAsync<InventoryBalanceResponse>(BalanceUrl(_item), Json));
    }

    [Fact]
    public async Task Exit_TakesOnlyTheAvailableQuantity()
    {
        await AddBalanceAsync(10m, 4m);

        using var refused = await PostMovementAsync(_manager, _item, "Exit", 6.001m);
        using var accepted = await PostMovementAsync(_manager, _item, "Exit", 6m);

        await AssertBadRequestAsync(refused, "solicitado 6.001, disponível 6");
        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
        Assert.Equal((4m, 4m, 0m), Quantities((await ReadAsync(accepted)).Balance));
        await AssertStoredAsync(_item, (4m, 4m, 0m), movements: 1);
    }

    [Fact]
    public async Task WriteOff_WithoutReservation_KeepsTheReservedQuantity()
    {
        await AddBalanceAsync(10m, 4m);

        using var omitted = await PostWriteOffAsync(_manager, _item, 2m);
        using var zero = await _manager.PostAsJsonAsync(
            WriteOffsUrl(_item), new { quantity = 1m, reservedQuantity = 0, reason = "Troca de óleo" });

        Assert.Equal(HttpStatusCode.Created, omitted.StatusCode);
        Assert.Equal(HttpStatusCode.Created, zero.StatusCode);
        Assert.Equal(InventoryMovementTypeEnum.Exit, (await ReadAsync(zero)).Movement.Type);
        await AssertStoredAsync(_item, (7m, 4m, 3m), movements: 2);
    }

    [Fact]
    public async Task WriteOff_WithReservedQuantity_ReturnsBadRequestAndChangesNothing()
    {
        await AddBalanceAsync(10m, 4m);

        using var response = await _manager.PostAsJsonAsync(
            WriteOffsUrl(_item), new { quantity = 3m, reservedQuantity = 3m, reason = "Troca de óleo" });

        await AssertBadRequestAsync(response, "ReservedQuantity");
        await AssertStoredAsync(_item, (10m, 4m, 6m), movements: 0);
    }

    [Fact]
    public async Task WriteOff_AboveTheAvailable_ReturnsBadRequestAndChangesNothing()
    {
        await AddBalanceAsync(10m, 4m);

        using var response = await PostWriteOffAsync(_manager, _item, 7m);

        await AssertBadRequestAsync(response, "disponível 6");
        await AssertStoredAsync(_item, (10m, 4m, 6m), movements: 0);
    }

    [Fact]
    public async Task ExitAndWriteOff_WithoutInventoryRecord_AreRefusedAndDoNotCreateIt()
    {
        using var exit = await PostMovementAsync(_manager, _item, "Exit", 1m);
        using var writeOff = await PostWriteOffAsync(_manager, _item, 1m);

        await AssertBadRequestAsync(exit, "disponível 0");
        await AssertBadRequestAsync(writeOff, "disponível 0");
        await AssertStoredAsync(_item, null, movements: 0);
    }

    [Fact]
    public async Task InactiveItem_AcceptsEntriesAndRefusesExitsAndWriteOffs()
    {
        using var entry = await PostMovementAsync(_manager, _inactiveItem, "Entry", 5m);
        using var exit = await PostMovementAsync(_manager, _inactiveItem, "Exit", 1m);
        using var writeOff = await PostWriteOffAsync(_manager, _inactiveItem, 1m);

        Assert.Equal(HttpStatusCode.Created, entry.StatusCode);
        await AssertBadRequestAsync(exit, "inativo");
        await AssertBadRequestAsync(writeOff, "inativo");
        await AssertStoredAsync(_inactiveItem, (5m, 0m, 5m), movements: 1);
        Assert.Single(await GetHistoryAsync(_inactiveItem));
    }

    [Theory]
    [InlineData("""{ "quantity": 1, "reason": "NF" }""")]
    [InlineData("""{ "type": "Adjustment", "quantity": 1, "reason": "NF" }""")]
    [InlineData("""{ "type": 3, "quantity": 1, "reason": "NF" }""")]
    [InlineData("""{ "type": "Entry", "reason": "NF" }""")]
    [InlineData("""{ "type": "Entry", "quantity": 0, "reason": "NF" }""")]
    [InlineData("""{ "type": "Entry", "quantity": -1, "reason": "NF" }""")]
    [InlineData("""{ "type": "Entry", "quantity": 1.0001, "reason": "NF" }""")]
    [InlineData("""{ "type": "Entry", "quantity": 10000000, "reason": "NF" }""")]
    [InlineData("""{ "type": "Entry", "quantity": 1 }""")]
    [InlineData("""{ "type": "Entry", "quantity": 1, "reason": "   " }""")]
    public async Task PostMovement_WithInvalidBody_ReturnsBadRequest(string body)
    {
        using var response = await PostJsonAsync(MovementsUrl(_item), body);

        await AssertBadRequestAsync(response);
        await AssertStoredAsync(_item, null, movements: 0);
    }

    [Theory]
    [InlineData("""{ "reason": "Uso" }""")]
    [InlineData("""{ "quantity": 0, "reason": "Uso" }""")]
    [InlineData("""{ "quantity": -1, "reason": "Uso" }""")]
    [InlineData("""{ "quantity": 1.0001, "reason": "Uso" }""")]
    [InlineData("""{ "quantity": 1 }""")]
    public async Task PostWriteOff_WithInvalidBody_ReturnsBadRequest(string body)
    {
        await AddBalanceAsync(10m, 4m);

        using var response = await PostJsonAsync(WriteOffsUrl(_item), body);

        await AssertBadRequestAsync(response);
        await AssertStoredAsync(_item, (10m, 4m, 6m), movements: 0);
    }

    [Fact]
    public async Task Reason_IsLimitedTo255Characters()
    {
        using var maximum = await PostMovementAsync(_manager, _item, "Entry", 1m, new string('ç', 255));
        using var above = await PostMovementAsync(_manager, _item, "Entry", 1m, new string('ç', 256));

        Assert.Equal(HttpStatusCode.Created, maximum.StatusCode);
        await AssertBadRequestAsync(above);
        Assert.Equal(new string('ç', 255), Assert.Single(await GetHistoryAsync(_item)).Reason);
    }

    [Fact]
    public async Task DateAndResponsibleSentByTheClient_AreIgnored()
    {
        using var response = await PostJsonAsync(MovementsUrl(_item), $$"""
            { "type": "Entry", "quantity": 1, "reason": "NF",
              "occurredAt": "2000-01-01T00:00:00Z", "responsibleId": "{{_mechanicUser.Id}}" }
            """);

        var movement = (await ReadAsync(response)).Movement;
        Assert.Equal(_managerUser.Id, movement.ResponsibleId);
        Assert.InRange(movement.OccurredAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
    }

    [Fact]
    public async Task UnknownItem_ReturnsNotFound()
    {
        var unknown = NewItem();

        using var movement = await PostMovementAsync(_manager, unknown, "Entry", 1m);
        using var writeOff = await PostWriteOffAsync(_manager, unknown, 1m);
        using var history = await _manager.GetAsync(MovementsUrl(unknown));

        foreach (var response in new[] { movement, writeOff, history })
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal("Peça ou insumo não encontrado", problem?.Title);
        }
    }

    [Fact]
    public async Task InactiveUserWithAValidToken_CannotRecordMovements()
    {
        await using (var db = _fixture.CreateContext())
        {
            await db.Users.Where(u => u.Id == _managerUser.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(u => u.IsActive, false));
        }

        using var response = await PostMovementAsync(_manager, _item, "Entry", 1m);

        await AssertBadRequestAsync(response, "inativo");
        await AssertStoredAsync(_item, null, movements: 0);
    }

    [Fact]
    public async Task History_IsOrderedNewestFirstAndMatchesThePhysicalQuantity()
    {
        Assert.Empty(await GetHistoryAsync(_item));

        var entry = await ReadAsync(await PostMovementAsync(_manager, _item, "Entry", 10m, "NF 1"));
        var exit = await ReadAsync(await PostMovementAsync(_manager, _item, "Exit", 2.5m, "Devolução"));
        var writeOff = await ReadAsync(await PostWriteOffAsync(_manager, _item, 1.25m));
        await PostMovementAsync(_manager, _inactiveItem, "Entry", 99m);

        var history = await GetHistoryAsync(_item);
        Assert.Equal([writeOff.Movement, exit.Movement, entry.Movement], history);
        Assert.Equal(
            writeOff.Balance.PhysicalQuantity,
            history.Sum(m => m.Type == InventoryMovementTypeEnum.Entry ? m.Quantity : -m.Quantity));
    }

    [Fact]
    public async Task History_HasNoRoutesToEditOrDelete()
    {
        var recorded = await ReadAsync(await PostMovementAsync(_manager, _item, "Entry", 1m));
        var url = MovementsUrl(_item);

        using var put = await _manager.PutAsJsonAsync(url, new { });
        using var delete = await _manager.DeleteAsync(url);
        using var putOne = await _manager.PutAsJsonAsync($"{url}/{recorded.Movement.Id}", new { });
        using var deleteOne = await _manager.DeleteAsync($"{url}/{recorded.Movement.Id}");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, put.StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, putOne.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteOne.StatusCode);
        Assert.Equal(recorded.Movement, Assert.Single(await GetHistoryAsync(_item)));
    }

    [Fact]
    public async Task Commit_WhenTheBalanceChangedAfterBeingRead_FailsAndSavesNeitherBalanceNorHistory()
    {
        await AddBalanceAsync(10m, 0m);
        await using var first = _fixture.CreateContext();
        await using var second = _fixture.CreateContext();
        var firstBalance = await first.InventoryBalances.SingleAsync(b => b.PartConsumableId == _item.Id);
        var secondBalance = await second.InventoryBalances.SingleAsync(b => b.PartConsumableId == _item.Id);

        // Both read 10, so both exits look valid
        first.Add(firstBalance.RegisterExit(new Quantity(6m), "Primeira", _managerUser.Id));
        second.Add(secondBalance.RegisterExit(new Quantity(6m), "Segunda", _managerUser.Id));
        await new UnitOfWork(first).CommitAsync();

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => new UnitOfWork(second).CommitAsync());
        await AssertStoredAsync(_item, (4m, 0m, 4m), movements: 1);
    }

    [Fact]
    public async Task Commit_WhenOnlyTheReservedQuantityChanged_AlsoFails()
    {
        await AddBalanceAsync(10m, 0m);
        await using var db = _fixture.CreateContext();
        var balance = await db.InventoryBalances.SingleAsync(b => b.PartConsumableId == _item.Id);
        await using (var other = _fixture.CreateContext())
        {
            await other.InventoryBalances.Where(b => b.PartConsumableId == _item.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(b => b.ReservedQuantity, new Quantity(5m)));
        }

        db.Add(balance.RegisterExit(new Quantity(6m), "Saída", _managerUser.Id));

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => new UnitOfWork(db).CommitAsync());
        await AssertStoredAsync(_item, (10m, 5m, 5m), movements: 0);
    }

    [Fact]
    public async Task Commit_WhenTheMovementCannotBeSaved_AlsoUndoesTheBalance()
    {
        await AddBalanceAsync(10m, 4m);
        await using var db = _fixture.CreateContext();
        var balance = await db.InventoryBalances.SingleAsync(b => b.PartConsumableId == _item.Id);

        // The responsible user does not exist, so the foreign key refuses the movement
        db.Add(balance.RegisterEntry(new Quantity(5m), "NF", Guid.NewGuid()));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => new UnitOfWork(db).CommitAsync());
        Assert.Contains("fk_inventory_movements_users_responsible_id", exception.GetBaseException().Message);
        await AssertStoredAsync(_item, (10m, 4m, 6m), movements: 0);
    }

    [Fact]
    public async Task SimultaneousExits_NeverWithdrawMoreThanTheStock()
    {
        await AddBalanceAsync(10m, 0m);

        var statuses = await SendTogetherAsync(() => PostMovementAsync(_manager, _item, "Exit", 6m));

        // The others are refused because the balance changed (409) or is no longer enough (400)
        Assert.Single(statuses, status => status == HttpStatusCode.Created);
        Assert.All(statuses, status => Assert.Contains(
            status, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict, HttpStatusCode.BadRequest }));
        await AssertStoredAsync(_item, (4m, 0m, 4m), movements: 1);
    }

    [Fact]
    public async Task SimultaneousFirstEntries_KeepBalanceAndHistoryEqual()
    {
        var statuses = await SendTogetherAsync(() => PostMovementAsync(_manager, _item, "Entry", 1m));

        var created = statuses.Count(status => status == HttpStatusCode.Created);
        Assert.InRange(created, 1, statuses.Length);
        Assert.All(statuses, status => Assert.Contains(
            status, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));
        await AssertStoredAsync(_item, (created, 0m, created), movements: created);
    }

    [Fact]
    public async Task Commit_WhenAnotherOperationCreatedTheBalanceFirst_ReportsAConflict()
    {
        await using var db = _fixture.CreateContext();
        var balance = InventoryBalance.Empty(_item.Id);
        db.AddRange(balance, balance.RegisterEntry(new Quantity(1m), "NF", _managerUser.Id));
        await AddBalanceAsync(10m, 4m);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => new UnitOfWork(db).CommitAsync());
        await AssertStoredAsync(_item, (10m, 4m, 6m), movements: 0);
    }

    [Fact]
    public async Task Table_RejectsZeroQuantityThroughTheCheckConstraint()
    {
        var recorded = await ReadAsync(await PostMovementAsync(_manager, _item, "Entry", 1m));
        await using var db = _fixture.CreateContext();

        // Raw SQL, because the domain does not allow the value to reach the database
        var exception = await Assert.ThrowsAnyAsync<DbException>(() => db.Database.ExecuteSqlAsync(
            $"UPDATE inventory_movements SET quantity = 0 WHERE reason = {recorded.Movement.Reason}"));

        Assert.Contains("CK_InventoryMovements_Quantity", exception.Message);
    }

    [Fact]
    public async Task Table_DoesNotLetTheItemOrTheResponsibleUserBeDeleted()
    {
        await PostMovementAsync(_manager, _item, "Entry", 1m);
        await using var db = _fixture.CreateContext();
        await db.InventoryBalances.Where(b => b.PartConsumableId == _item.Id).ExecuteDeleteAsync();

        var item = await Assert.ThrowsAnyAsync<DbException>(
            () => db.PartsConsumables.Where(i => i.Id == _item.Id).ExecuteDeleteAsync());
        var user = await Assert.ThrowsAnyAsync<DbException>(
            () => db.Users.Where(u => u.Id == _managerUser.Id).ExecuteDeleteAsync());

        Assert.Contains("fk_inventory_movements_parts_consumables_part_consumable_id", item.Message);
        Assert.Contains("fk_inventory_movements_users_responsible_id", user.Message);
    }

    private static string BalanceUrl(PartConsumable item) => $"/api/inventory/{item.Id}";

    private static string MovementsUrl(PartConsumable item) => $"{BalanceUrl(item)}/movements";

    private static string WriteOffsUrl(PartConsumable item) => $"{BalanceUrl(item)}/write-offs";

    private static User NewUser(UserRoleEnum role) =>
        new($"IT {role}", $"it-{Guid.NewGuid():N}@oficina.com", "unused", role);

    private static PartConsumable NewItem()
    {
        var code = $"IT{Guid.NewGuid():N}";
        return new PartConsumable(code, code, null, PartConsumableTypeEnum.Part, new Money(35.90m));
    }

    private static Task<HttpResponseMessage> PostMovementAsync(
        HttpClient client, PartConsumable item, string type, decimal quantity, string? reason = null) =>
        client.PostAsJsonAsync(MovementsUrl(item), new { type, quantity, reason = reason ?? $"NF {item.Code}" });

    private static Task<HttpResponseMessage> PostWriteOffAsync(HttpClient client, PartConsumable item, decimal quantity) =>
        client.PostAsJsonAsync(WriteOffsUrl(item), new { quantity, reason = "Troca de óleo" });

    private async Task<HttpResponseMessage> PostJsonAsync(string url, string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await _manager.PostAsync(url, content);
    }

    private static async Task<HttpStatusCode[]> SendTogetherAsync(Func<Task<HttpResponseMessage>> send)
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(send)));
        var statuses = responses.Select(response => response.StatusCode).ToArray();
        foreach (var response in responses)
            response.Dispose();

        return statuses;
    }

    private async Task AddBalanceAsync(decimal physical, decimal reserved)
    {
        await using var db = _fixture.CreateContext();
        db.InventoryBalances.Add(new InventoryBalance(_item.Id, new(physical), new(reserved), Quantity.Zero));
        await db.SaveChangesAsync();
    }

    private async Task<InventoryMovementResponse[]> GetHistoryAsync(PartConsumable item) =>
        (await _manager.GetFromJsonAsync<InventoryMovementResponse[]>(MovementsUrl(item), Json))!;

    private static async Task<RecordedMovementResponse> ReadAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<RecordedMovementResponse>(Json))!;
    }

    private static (decimal, decimal, decimal) Quantities(InventoryBalanceResponse balance) =>
        (balance.PhysicalQuantity, balance.ReservedQuantity, balance.AvailableQuantity);

    // Reads the tables directly. A null balance means that the item has no inventory record
    private async Task AssertStoredAsync(
        PartConsumable item, (decimal Physical, decimal Reserved, decimal Available)? expected, int movements)
    {
        await using var db = _fixture.CreateContext();
        var balance = await db.InventoryBalances.AsNoTracking()
            .SingleOrDefaultAsync(b => b.PartConsumableId == item.Id);

        Assert.Equal(
            expected,
            balance is null
                ? null
                : (balance.PhysicalQuantity.Value, balance.ReservedQuantity.Value, balance.AvailableQuantity.Value));
        Assert.Equal(movements, await db.InventoryMovements.CountAsync(m => m.PartConsumableId == item.Id));
    }

    private static async Task AssertBadRequestAsync(HttpResponseMessage response, string? detail = null)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        if (detail is not null)
            Assert.Contains(detail, (await response.Content.ReadFromJsonAsync<ProblemDetails>())?.Detail);
    }
}
