using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Features.InventoryMovements;
using TechChallengeWorkshop.Application.Features.InventoryMovements.GetInventoryMovements;
using TechChallengeWorkshop.Application.Features.InventoryMovements.RegisterInventoryMovement;
using TechChallengeWorkshop.Application.Features.InventoryMovements.WriteOffInventory;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.InventoryMovementUnitTests;

public class InventoryMovementHandlersTests
{
    private readonly PartConsumable _item =
        new("FLT-001", "Filtro de óleo", null, PartConsumableTypeEnum.Part, new Money(35.90m));
    private readonly User _user = new("Ana", "ana@oficina.com", "hash", UserRoleEnum.Manager);
    private readonly FakeBalanceRepository _balances = new();
    private readonly FakeMovementRepository _movements = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private RegisterInventoryMovementHandler RegisterHandler() =>
        new(new FakeItemRepository(_item), _balances, _movements, new FakeUserRepository(_user), _unitOfWork);

    private WriteOffInventoryHandler WriteOffHandler() =>
        new(new FakeItemRepository(_item), _balances, _movements, new FakeUserRepository(_user), _unitOfWork);

    private GetInventoryMovementsHandler HistoryHandler() => new(new FakeItemRepository(_item), _movements);

    [Fact]
    public async Task Entry_WithoutInventoryRecord_CreatesItAndCommitsOnce()
    {
        var result = await RegisterAsync(InventoryMovementTypeEnum.Entry, 5m);

        var balance = Assert.Single(_balances.Items);
        Assert.Equal(new Quantity(5m), balance.PhysicalQuantity);
        var movement = Assert.Single(_movements.Items);
        Assert.Equal(InventoryMovementResult.FromEntity(movement), result!.Movement);
        Assert.Equal(_user.Id, movement.ResponsibleId);
        Assert.Equal(_item.Id, result.Balance.PartConsumableId);
        Assert.Equal(5m, result.Balance.AvailableQuantity);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Entry_WithInventoryRecord_UpdatesTheSameOne()
    {
        var balance = AddBalance(10m, 4m);

        var result = await RegisterAsync(InventoryMovementTypeEnum.Entry, 5m);

        Assert.Same(balance, Assert.Single(_balances.Items));
        Assert.Equal((15m, 4m, 11m),
            (result!.Balance.PhysicalQuantity, result.Balance.ReservedQuantity, result.Balance.AvailableQuantity));
        Assert.Single(_movements.Items);
    }

    [Fact]
    public async Task Entry_OnAnInactiveItem_IsAccepted()
    {
        _item.Deactivate();

        var result = await RegisterAsync(InventoryMovementTypeEnum.Entry, 1m);

        Assert.False(result!.Balance.IsActive);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Exit_ReducesTheBalanceAndRecordsTheMovement()
    {
        AddBalance(10m, 4m);

        var result = await RegisterAsync(InventoryMovementTypeEnum.Exit, 6m);

        Assert.Equal((4m, 4m, 0m),
            (result!.Balance.PhysicalQuantity, result.Balance.ReservedQuantity, result.Balance.AvailableQuantity));
        Assert.Equal(InventoryMovementTypeEnum.Exit, Assert.Single(_movements.Items).Type);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task WriteOff_ReducesTheBalanceAndRecordsAnExit()
    {
        AddBalance(10m, 4m);

        var result = await WriteOffAsync(3m);

        Assert.Equal((7m, 4m, 3m),
            (result!.Balance.PhysicalQuantity, result.Balance.ReservedQuantity, result.Balance.AvailableQuantity));
        Assert.Equal(InventoryMovementTypeEnum.Exit, Assert.Single(_movements.Items).Type);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public async Task WriteOff_WithReservedQuantity_IsRefusedUntilReservationsExist(int reservedQuantity)
    {
        AddBalance(10m, 4m);

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => WriteOffAsync(3m, reservedQuantity));

        Assert.StartsWith("ReservedQuantity:", exception.Message);
        AssertNothingSaved();
    }

    [Fact]
    public async Task ExitAndWriteOff_AboveTheAvailable_AreRefused()
    {
        AddBalance(10m, 4m);

        await Assert.ThrowsAsync<InsufficientStockException>(
            () => RegisterAsync(InventoryMovementTypeEnum.Exit, 6.001m));
        await Assert.ThrowsAsync<InsufficientStockException>(() => WriteOffAsync(6.001m));

        AssertNothingSaved();
    }

    [Fact]
    public async Task ExitAndWriteOff_WithoutInventoryRecord_AreRefusedAndDoNotCreateIt()
    {
        await Assert.ThrowsAsync<InsufficientStockException>(
            () => RegisterAsync(InventoryMovementTypeEnum.Exit, 1m));
        await Assert.ThrowsAsync<InsufficientStockException>(() => WriteOffAsync(1m));

        Assert.Empty(_balances.Items);
        AssertNothingSaved();
    }

    [Fact]
    public async Task ExitAndWriteOff_OnAnInactiveItem_AreRefused()
    {
        AddBalance(10m, 4m);
        _item.Deactivate();

        await Assert.ThrowsAsync<InactivePartConsumableException>(
            () => RegisterAsync(InventoryMovementTypeEnum.Exit, 1m));
        await Assert.ThrowsAsync<InactivePartConsumableException>(() => WriteOffAsync(1m));

        AssertNothingSaved();
    }

    public static TheoryData<decimal, Type> InvalidQuantities() => new()
    {
        { 0m, typeof(InvalidMovementQuantityException) },
        { -1m, typeof(NegativeQuantityException) },
        { 1.0001m, typeof(InvalidQuantityPrecisionException) },
        { 10_000_000m, typeof(QuantityCeilingException) }
    };

    [Theory]
    [MemberData(nameof(InvalidQuantities))]
    public async Task EveryOperation_WithInvalidQuantity_IsRefused(decimal quantity, Type expected)
    {
        AddBalance(10m, 4m);

        await Assert.ThrowsAsync(expected, () => RegisterAsync(InventoryMovementTypeEnum.Entry, quantity));
        await Assert.ThrowsAsync(expected, () => RegisterAsync(InventoryMovementTypeEnum.Exit, quantity));
        await Assert.ThrowsAsync(expected, () => WriteOffAsync(quantity));

        AssertNothingSaved();
    }

    [Fact]
    public async Task Register_WithUndefinedType_IsRefused()
    {
        await Assert.ThrowsAsync<InvalidInventoryMovementTypeException>(
            () => RegisterAsync((InventoryMovementTypeEnum)3, 1m));

        AssertNothingSaved();
    }

    [Fact]
    public async Task EveryOperation_WithInactiveUser_IsRefused()
    {
        AddBalance(10m, 4m);
        _user.Deactivate();

        await Assert.ThrowsAsync<ValidationException>(() => RegisterAsync(InventoryMovementTypeEnum.Entry, 1m));
        await Assert.ThrowsAsync<ValidationException>(() => WriteOffAsync(1m));

        AssertNothingSaved();
    }

    [Fact]
    public async Task EveryOperation_WithUnknownItem_ReturnsNull()
    {
        var unknown = Guid.NewGuid();

        Assert.Null(await RegisterHandler().HandleAsync(
            new(unknown, InventoryMovementTypeEnum.Entry, 1m, "NF", _user.Id)));
        Assert.Null(await WriteOffHandler().HandleAsync(new(unknown, 1m, 0m, "Uso", _user.Id)));
        Assert.Null(await HistoryHandler().HandleAsync(new(unknown)));

        AssertNothingSaved();
    }

    [Fact]
    public async Task History_ReturnsTheMovementsOfTheItem()
    {
        Assert.Empty((await HistoryHandler().HandleAsync(new(_item.Id)))!);

        var entry = await RegisterAsync(InventoryMovementTypeEnum.Entry, 5m);
        _item.Deactivate();

        Assert.Equal(entry!.Movement, Assert.Single((await HistoryHandler().HandleAsync(new(_item.Id)))!));
    }

    private Task<RecordedMovementResult?> RegisterAsync(InventoryMovementTypeEnum type, decimal quantity) =>
        RegisterHandler().HandleAsync(new(_item.Id, type, quantity, "NF 1234", _user.Id));

    private Task<RecordedMovementResult?> WriteOffAsync(decimal quantity, decimal reservedQuantity = 0m) =>
        WriteOffHandler().HandleAsync(new(_item.Id, quantity, reservedQuantity, "Troca de óleo", _user.Id));

    private InventoryBalance AddBalance(decimal physical, decimal reserved)
    {
        var balance = new InventoryBalance(_item.Id, new(physical), new(reserved), Quantity.Zero);
        _balances.Items.Add(balance);
        return balance;
    }

    private void AssertNothingSaved()
    {
        Assert.Empty(_movements.Items);
        Assert.Equal(0, _unitOfWork.Commits);
        Assert.All(_balances.Items, balance => Assert.Equal(new Quantity(10m), balance.PhysicalQuantity));
    }

    private sealed class FakeItemRepository(PartConsumable item) : IPartConsumableRepository
    {
        public Task<PartConsumable?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == item.Id ? item : null);

        public Task<IReadOnlyList<PartConsumable>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        // The movement use cases never list or change the items
        public void Add(PartConsumable partConsumable) => throw new NotSupportedException();

        public Task<bool> ExistsByCodeAsync(
            string code,
            Guid? exceptId = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<PartConsumable?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<PartConsumable>> GetAllAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeUserRepository(User user) : IUserRepository
    {
        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == user.Id ? user : null);

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeBalanceRepository : IInventoryBalanceRepository
    {
        public List<InventoryBalance> Items { get; } = [];

        public void Add(InventoryBalance inventoryBalance) => Items.Add(inventoryBalance);

        public Task<InventoryBalance?> GetByPartConsumableIdForUpdateAsync(
            Guid partConsumableId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(b => b.PartConsumableId == partConsumableId));

        // Untracked reads: a handler that used them to change a balance would lose the change
        public Task<InventoryBalance?> GetByPartConsumableIdAsync(
            Guid partConsumableId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<InventoryBalance>> GetAllAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeMovementRepository : IInventoryMovementRepository
    {
        public List<InventoryMovement> Items { get; } = [];

        public void Add(InventoryMovement inventoryMovement) => Items.Add(inventoryMovement);

        public Task<IReadOnlyList<InventoryMovement>> GetByPartConsumableIdAsync(
            Guid partConsumableId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<InventoryMovement>>(
                Items.Where(movement => movement.PartConsumableId == partConsumableId).ToArray());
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
