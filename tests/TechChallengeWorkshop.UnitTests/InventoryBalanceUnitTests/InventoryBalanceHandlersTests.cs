using TechChallengeWorkshop.Application.Features.InventoryBalances;
using TechChallengeWorkshop.Application.Features.InventoryBalances.GetInventoryBalanceByPartConsumableId;
using TechChallengeWorkshop.Application.Features.InventoryBalances.GetInventoryBalances;
using TechChallengeWorkshop.Application.Features.InventoryBalances.SetMinimumStock;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.InventoryBalanceUnitTests;

public class InventoryBalanceHandlersTests
{
    private readonly FakePartConsumableRepository _items = new();
    private readonly FakeInventoryBalanceRepository _balances = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private GetInventoryBalancesHandler GetAllHandler() => new(_items, _balances);

    private GetInventoryBalanceByPartConsumableIdHandler GetByIdHandler() => new(_items, _balances);

    private SetMinimumStockHandler SetMinimumHandler() => new(_items, _balances, _unitOfWork);

    [Fact]
    public async Task GetById_ReturnsTheItemWithItsBalancesAndAlert()
    {
        var item = AddItem("FLT-001");
        AddBalance(item, physical: 10m, reserved: 4m, minimum: 8m);

        var result = await GetByIdHandler().HandleAsync(new(item.Id));

        Assert.Equal(
            new InventoryBalanceResult(
                item.Id, "FLT-001", "Filtro de óleo", PartConsumableTypeEnum.Part, true, 10m, 4m, 6m, 8m, true),
            result);
    }

    [Fact]
    public async Task GetById_WithoutInventoryRecord_ReturnsZerosAndDoesNotCreateIt()
    {
        var item = AddItem("FLT-001");

        var result = await GetByIdHandler().HandleAsync(new(item.Id));

        Assert.Equal(
            new InventoryBalanceResult(
                item.Id, "FLT-001", "Filtro de óleo", PartConsumableTypeEnum.Part, true, 0m, 0m, 0m, 0m, false),
            result);
        Assert.Empty(_balances.Items);
    }

    [Fact]
    public async Task GetById_WithInactiveItem_StillReturnsTheBalance()
    {
        var item = AddItem("FLT-001");
        item.Deactivate();
        AddBalance(item, physical: 3m, reserved: 1m, minimum: 0m);

        var result = await GetByIdHandler().HandleAsync(new(item.Id));

        Assert.False(result!.IsActive);
        Assert.Equal(2m, result.AvailableQuantity);
    }

    [Fact]
    public async Task GetById_WithUnknownItem_ReturnsNull() =>
        Assert.Null(await GetByIdHandler().HandleAsync(new(Guid.NewGuid())));

    [Fact]
    public async Task GetAll_MatchesEachItemWithItsOwnBalance()
    {
        var first = AddItem("FLT-001");
        var withoutRecord = AddItem("FLT-002");
        var third = AddItem("FLT-003");
        // Added in another order, so matching by position would fail
        AddBalance(third, physical: 9m, reserved: 0m, minimum: 1m);
        AddBalance(first, physical: 5m, reserved: 5m, minimum: 1m);

        var results = await GetAllHandler().HandleAsync(new());

        Assert.Equal([first.Id, withoutRecord.Id, third.Id], results.Select(result => result.PartConsumableId));
        Assert.Equal([0m, 0m, 9m], results.Select(result => result.AvailableQuantity));
        Assert.Equal([true, false, false], results.Select(result => result.IsBelowMinimum));
    }

    [Fact]
    public async Task GetAll_WithNoItems_ReturnsEmptyList() =>
        Assert.Empty(await GetAllHandler().HandleAsync(new()));

    [Fact]
    public async Task SetMinimumStock_WithoutInventoryRecord_CreatesItAndCommitsOnce()
    {
        var item = AddItem("FLT-001");

        var result = await SetMinimumHandler().HandleAsync(new(item.Id, 2.5m));

        var saved = Assert.Single(_balances.Items);
        Assert.Equal(item.Id, saved.PartConsumableId);
        Assert.Equal(new Quantity(2.5m), saved.MinimumStock);
        Assert.Equal(Quantity.Zero, saved.PhysicalQuantity);
        Assert.Equal(2.5m, result!.MinimumStock);
        Assert.True(result.IsBelowMinimum);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task SetMinimumStock_WithInventoryRecord_UpdatesItAndKeepsTheBalances()
    {
        var item = AddItem("FLT-001");
        var balance = AddBalance(item, physical: 10m, reserved: 4m, minimum: 8m);

        var result = await SetMinimumHandler().HandleAsync(new(item.Id, 6m));

        Assert.Same(balance, Assert.Single(_balances.Items));
        Assert.Equal(new Quantity(6m), balance.MinimumStock);
        Assert.Equal(
            new InventoryBalanceResult(
                item.Id, "FLT-001", "Filtro de óleo", PartConsumableTypeEnum.Part, true, 10m, 4m, 6m, 6m, false),
            result);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task SetMinimumStock_WithUnknownItem_ReturnsNullAndDoesNotCommit()
    {
        Assert.Null(await SetMinimumHandler().HandleAsync(new(Guid.NewGuid(), 1m)));

        Assert.Empty(_balances.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    public static TheoryData<decimal, Type> InvalidMinimums() => new()
    {
        { -0.001m, typeof(NegativeQuantityException) },
        { 1.0001m, typeof(InvalidQuantityPrecisionException) },
        { 10_000_000m, typeof(QuantityCeilingException) }
    };

    [Theory]
    [MemberData(nameof(InvalidMinimums))]
    public async Task SetMinimumStock_WithInvalidValue_KeepsTheDataAndDoesNotCommit(decimal minimum, Type expected)
    {
        var item = AddItem("FLT-001");
        var balance = AddBalance(item, physical: 10m, reserved: 4m, minimum: 8m);

        await Assert.ThrowsAsync(expected, () => SetMinimumHandler().HandleAsync(new(item.Id, minimum)));

        Assert.Equal(new Quantity(8m), balance.MinimumStock);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    private PartConsumable AddItem(string code)
    {
        var item = new PartConsumable(code, "Filtro de óleo", null, PartConsumableTypeEnum.Part, new Money(35.90m));
        _items.Items.Add(item);
        return item;
    }

    private InventoryBalance AddBalance(PartConsumable item, decimal physical, decimal reserved, decimal minimum)
    {
        var balance = new InventoryBalance(item.Id, new(physical), new(reserved), new(minimum));
        _balances.Items.Add(balance);
        return balance;
    }

    private sealed class FakePartConsumableRepository : IPartConsumableRepository
    {
        public List<PartConsumable> Items { get; } = [];

        public Task<PartConsumable?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => item.Id == id));

        public Task<IReadOnlyList<PartConsumable>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<PartConsumable>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PartConsumable>>(Items.ToArray());

        // The inventory use cases never change the item itself
        public void Add(PartConsumable partConsumable) => throw new NotSupportedException();

        public Task<bool> ExistsByCodeAsync(
            string code,
            Guid? exceptId = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<PartConsumable?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeInventoryBalanceRepository : IInventoryBalanceRepository
    {
        public List<InventoryBalance> Items { get; } = [];

        public void Add(InventoryBalance inventoryBalance) => Items.Add(inventoryBalance);

        // Returns a copy, like the untracked query: a handler that edits it would not change the stored balance
        public Task<InventoryBalance?> GetByPartConsumableIdAsync(
            Guid partConsumableId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Where(b => b.PartConsumableId == partConsumableId).Select(Copy).SingleOrDefault());

        public Task<InventoryBalance?> GetByPartConsumableIdForUpdateAsync(
            Guid partConsumableId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(b => b.PartConsumableId == partConsumableId));

        public Task<IReadOnlyList<InventoryBalance>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<InventoryBalance>>(Items.Select(Copy).ToArray());

        private static readonly System.Reflection.MethodInfo Clone = typeof(object).GetMethod(
            nameof(MemberwiseClone),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;

        private static InventoryBalance Copy(InventoryBalance balance) =>
            (InventoryBalance)Clone.Invoke(balance, null)!;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Commits { get; private set; }

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            Commits++;
            return Task.CompletedTask;
        }
    }
}
