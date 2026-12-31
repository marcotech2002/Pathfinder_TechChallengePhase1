using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.PartsConsumables;
using TechChallengeWorkshop.Application.Features.PartsConsumables.CreatePartConsumable;
using TechChallengeWorkshop.Application.Features.PartsConsumables.DeactivatePartConsumable;
using TechChallengeWorkshop.Application.Features.PartsConsumables.GetPartConsumableById;
using TechChallengeWorkshop.Application.Features.PartsConsumables.GetPartsConsumables;
using TechChallengeWorkshop.Application.Features.PartsConsumables.UpdatePartConsumable;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.PartConsumableUnitTests;

public class PartConsumableHandlersTests
{
    private readonly FakeRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private CreatePartConsumableHandler CreateHandler() => new(_repository, _unitOfWork);

    private UpdatePartConsumableHandler UpdateHandler() => new(_repository, _unitOfWork);

    private DeactivatePartConsumableHandler DeactivateHandler() => new(_repository, _unitOfWork);

    [Fact]
    public async Task Create_WithValidCommand_NormalizesTheCodeAndCommitsOnce()
    {
        var result = await CreateHandler().HandleAsync(
            new(" flt-001 ", "Filtro de óleo", "Rosca 3/4", PartConsumableTypeEnum.Part, 35.90m));

        var saved = Assert.Single(_repository.Items);
        Assert.Equal(
            new PartConsumableResult(
                saved.Id, "FLT-001", "Filtro de óleo", "Rosca 3/4", PartConsumableTypeEnum.Part, 35.90m, true),
            result);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Create_WithZeroPrice_IsAccepted()
    {
        var result = await CreateHandler().HandleAsync(
            new("BRD-001", "Brinde", null, PartConsumableTypeEnum.Consumable, 0m));

        Assert.Equal(0m, result.Price);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Create_WithCodeAlreadyRegisteredInAnotherFormat_ThrowsConflictAndDoesNotPersist()
    {
        AddItem("FLT-001");

        await Assert.ThrowsAsync<PartConsumableConflictException>(
            () => CreateHandler().HandleAsync(new(" flt-001 ", "Outro", null, PartConsumableTypeEnum.Part, 10m)));

        Assert.Single(_repository.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Create_WithCodeOfAnInactiveItem_ThrowsConflict()
    {
        AddItem("FLT-001").Deactivate();

        await Assert.ThrowsAsync<PartConsumableConflictException>(
            () => CreateHandler().HandleAsync(new("FLT-001", "Outro", null, PartConsumableTypeEnum.Part, 10m)));

        Assert.Equal(0, _unitOfWork.Commits);
    }

    public static TheoryData<CreatePartConsumableCommand, Type> InvalidCommands() => new()
    {
        { new(" ", "Filtro", null, PartConsumableTypeEnum.Part, 10m), typeof(EmptyPartConsumableCodeException) },
        { new("FLT-001", " ", null, PartConsumableTypeEnum.Part, 10m), typeof(EmptyPartConsumableNameException) },
        { new("FLT-001", "Filtro", null, 0, 10m), typeof(InvalidPartConsumableTypeException) },
        { new("FLT-001", "Filtro", null, PartConsumableTypeEnum.Part, -0.01m), typeof(NegativeMoneyException) },
        { new("FLT-001", "Filtro", null, PartConsumableTypeEnum.Part, 10.999m), typeof(InvalidMoneyPrecisionException) },
        { new("FLT-001", "Filtro", null, PartConsumableTypeEnum.Part, 10_000_000_000m), typeof(PriceCeilingException) }
    };

    [Theory]
    [MemberData(nameof(InvalidCommands))]
    public async Task Create_WithInvalidData_DoesNotAddOrCommit(CreatePartConsumableCommand command, Type expected)
    {
        await Assert.ThrowsAsync(expected, () => CreateHandler().HandleAsync(command));

        Assert.Empty(_repository.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_KeepingItsOwnCode_DoesNotConflict()
    {
        var item = AddItem("FLT-001");

        var result = await UpdateHandler().HandleAsync(
            new(item.Id, "flt-001", "Filtro novo", "Atualizado", PartConsumableTypeEnum.Consumable, 40m));

        Assert.Equal(
            new PartConsumableResult(
                item.Id, "FLT-001", "Filtro novo", "Atualizado", PartConsumableTypeEnum.Consumable, 40m, true),
            result);
        Assert.Equal("Filtro novo", item.Name);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_ToANewCode_ChangesIt()
    {
        var item = AddItem("FLT-001");

        var result = await UpdateHandler().HandleAsync(
            new(item.Id, " flt-002 ", "Filtro", null, PartConsumableTypeEnum.Part, 10m));

        Assert.Equal("FLT-002", result!.Code);
    }

    [Fact]
    public async Task Update_ToTheCodeOfAnotherItem_ThrowsConflictAndKeepsTheData()
    {
        AddItem("FLT-001");
        var item = AddItem("FLT-002");

        await Assert.ThrowsAsync<PartConsumableConflictException>(
            () => UpdateHandler().HandleAsync(
                new(item.Id, " flt-001 ", "Outro", null, PartConsumableTypeEnum.Part, 10m)));

        Assert.Equal("FLT-002", item.Code);
        Assert.Equal("Filtro de óleo", item.Name);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_WithInvalidData_DoesNotCommit()
    {
        var item = AddItem("FLT-001");

        await Assert.ThrowsAnyAsync<DomainException>(
            () => UpdateHandler().HandleAsync(
                new(item.Id, "FLT-001", "Filtro", null, PartConsumableTypeEnum.Part, -1m)));

        Assert.Equal(new Money(35.90m), item.Price);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_WithUnknownId_ReturnsNullAndDoesNotCommit()
    {
        var result = await UpdateHandler().HandleAsync(
            new(Guid.NewGuid(), "FLT-001", "Filtro", null, PartConsumableTypeEnum.Part, 10m));

        Assert.Null(result);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Deactivate_KeepsTheItemAvailableForViewing()
    {
        var item = AddItem("FLT-001");

        Assert.True(await DeactivateHandler().HandleAsync(new(item.Id)));

        Assert.Equal(1, _unitOfWork.Commits);
        var byId = await new GetPartConsumableByIdHandler(_repository).HandleAsync(new(item.Id));
        Assert.False(byId!.IsActive);
        var listed = Assert.Single(await new GetPartsConsumablesHandler(_repository).HandleAsync(new()));
        Assert.Equal(byId, listed);
    }

    [Fact]
    public async Task Deactivate_AnInactiveItem_SucceedsAgain()
    {
        var item = AddItem("FLT-001");
        item.Deactivate();

        Assert.True(await DeactivateHandler().HandleAsync(new(item.Id)));
        Assert.False(item.IsActive);
    }

    [Fact]
    public async Task Deactivate_WithUnknownId_ReturnsFalseAndDoesNotCommit()
    {
        Assert.False(await DeactivateHandler().HandleAsync(new(Guid.NewGuid())));
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task GetById_WithUnknownId_ReturnsNull() =>
        Assert.Null(await new GetPartConsumableByIdHandler(_repository).HandleAsync(new(Guid.NewGuid())));

    [Fact]
    public async Task GetAll_WithNoItems_ReturnsEmptyList() =>
        Assert.Empty(await new GetPartsConsumablesHandler(_repository).HandleAsync(new()));

    private PartConsumable AddItem(string code)
    {
        var item = new PartConsumable(code, "Filtro de óleo", null, PartConsumableTypeEnum.Part, new Money(35.90m));
        _repository.Items.Add(item);
        return item;
    }

    private sealed class FakeRepository : IPartConsumableRepository
    {
        public List<PartConsumable> Items { get; } = [];

        public void Add(PartConsumable partConsumable) => Items.Add(partConsumable);

        public Task<IReadOnlyList<PartConsumable>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> ExistsByCodeAsync(
            string code,
            Guid? exceptId = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(item => item.Code == code && item.Id != exceptId));

        // Returns a copy, like the untracked query: a handler that edits it would not change the stored item
        public Task<PartConsumable?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Where(item => item.Id == id).Select(Copy).SingleOrDefault());

        public Task<PartConsumable?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => item.Id == id));

        public Task<IReadOnlyList<PartConsumable>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PartConsumable>>(Items.Select(Copy).ToArray());

        private static readonly System.Reflection.MethodInfo Clone = typeof(object).GetMethod(
            nameof(MemberwiseClone),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;

        private static PartConsumable Copy(PartConsumable item) => (PartConsumable)Clone.Invoke(item, null)!;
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
