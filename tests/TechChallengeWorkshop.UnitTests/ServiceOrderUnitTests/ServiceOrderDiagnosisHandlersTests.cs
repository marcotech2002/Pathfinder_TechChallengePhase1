using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderDiagnosis;
using TechChallengeWorkshop.Application.Features.ServiceOrders.RecordServiceOrderDiagnosis;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.ServiceOrderUnitTests;

public class ServiceOrderDiagnosisHandlersTests
{
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ServiceOrder _serviceOrder;
    private readonly CatalogService _alignment = new("Alinhamento", null, new Money(120.50m), 60);
    private readonly PartConsumable _oil = new("OLEO-5W30", "Óleo 5W30", null, PartConsumableTypeEnum.Consumable, new Money(45.90m));
    private readonly FakeServiceOrderRepository _serviceOrders;
    private readonly FakeCatalogServiceRepository _catalogServices;
    private readonly FakePartConsumableRepository _parts;

    public ServiceOrderDiagnosisHandlersTests()
    {
        var customerId = Guid.NewGuid();
        var vehicle = new Vehicle(customerId, new Plate("ABC1234"), "Fiat", "Uno", 2010);
        _serviceOrder = new ServiceOrder(customerId, vehicle, Guid.NewGuid());
        _serviceOrders = new FakeServiceOrderRepository(_serviceOrder, _unitOfWork);
        _catalogServices = new FakeCatalogServiceRepository(_alignment);
        _parts = new FakePartConsumableRepository(_oil);
    }

    [Fact]
    public async Task Record_WithValidItems_LocksTheOrderRecordsAndCommitsOnce()
    {
        var result = await RecordHandler().HandleAsync(Command(
            [new DiagnosedServiceInput(_alignment.Id, 2)],
            [new DiagnosedPartInput(_oil.Id, 1.5m)]));

        Assert.NotNull(result);
        Assert.True(_serviceOrders.LockedInsideTransaction);
        Assert.Equal(1, _unitOfWork.Commits);
        Assert.Equal("Pneus desalinhados.", _serviceOrder.Diagnosis);

        var service = Assert.Single(result.Services);
        Assert.Equal("Alinhamento", service.Name);
        Assert.Equal(2, service.Quantity);
        Assert.Equal(120.50m, service.UnitPrice);
        var part = Assert.Single(result.Parts);
        Assert.Equal("OLEO-5W30", part.Code);
        Assert.Equal(1.5m, part.Quantity);
    }

    [Fact]
    public async Task Record_LooksUpEachCatalogTableOnlyOnce()
    {
        await RecordHandler().HandleAsync(Command(
            [new DiagnosedServiceInput(_alignment.Id, 1)],
            [new DiagnosedPartInput(_oil.Id, 1)]));

        Assert.Equal(1, _catalogServices.Lookups);
        Assert.Equal(1, _parts.Lookups);
    }

    [Fact]
    public async Task Record_ForUnknownServiceOrder_ReturnsNullWithoutCommitting()
    {
        var command = Command([new DiagnosedServiceInput(_alignment.Id, 1)], []) with { ServiceOrderId = Guid.NewGuid() };

        Assert.Null(await RecordHandler().HandleAsync(command));
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Record_ForOrderAfterTheDiagnosisStage_ThrowsConflictWithoutCommitting()
    {
        typeof(ServiceOrder).GetProperty(nameof(ServiceOrder.Status))!
            .SetValue(_serviceOrder, ServiceOrderStatusEnum.InProgress);

        await Assert.ThrowsAsync<ServiceOrderNotInDiagnosisStageException>(
            () => RecordHandler().HandleAsync(Command([new DiagnosedServiceInput(_alignment.Id, 1)], [])));
        Assert.Equal(0, _unitOfWork.Commits);
        Assert.Equal(0, _catalogServices.Lookups);
    }

    [Fact]
    public async Task Record_WithUnknownService_ThrowsValidationNamingTheItem()
    {
        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => RecordHandler().HandleAsync(Command(
                [new DiagnosedServiceInput(_alignment.Id, 1), new DiagnosedServiceInput(Guid.NewGuid(), 1)], [])));

        Assert.StartsWith("Services[1].CatalogServiceId:", exception.Message);
        Assert.Equal(0, _unitOfWork.Commits);
        Assert.Null(_serviceOrder.Diagnosis);
    }

    [Fact]
    public async Task Record_WithUnknownPart_ThrowsValidationNamingTheItem()
    {
        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => RecordHandler().HandleAsync(Command([], [new DiagnosedPartInput(Guid.NewGuid(), 1)])));

        Assert.StartsWith("Parts[0].PartConsumableId:", exception.Message);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Record_WhenADomainRuleFails_DoesNotCommit()
    {
        await Assert.ThrowsAsync<InvalidDiagnosedServiceQuantityException>(
            () => RecordHandler().HandleAsync(Command([new DiagnosedServiceInput(_alignment.Id, 0)], [])));
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Get_ReturnsTheDiagnosisWithTheCatalogNamesOfItsItems()
    {
        _serviceOrder.RecordDiagnosis("Pneus.", [new DiagnosedService(_alignment, 1)], [new DiagnosedPart(_oil, 2)]);

        var result = await new GetServiceOrderDiagnosisHandler(_serviceOrders, _catalogServices, _parts)
            .HandleAsync(_serviceOrder.Id);

        Assert.Equal("Pneus.", result!.Diagnosis);
        Assert.Equal("Alinhamento", Assert.Single(result.Services).Name);
        Assert.Equal("Óleo 5W30", Assert.Single(result.Parts).Name);
    }

    [Fact]
    public async Task Get_ForUnknownServiceOrder_ReturnsNull()
    {
        var result = await new GetServiceOrderDiagnosisHandler(_serviceOrders, _catalogServices, _parts)
            .HandleAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    private RecordServiceOrderDiagnosisHandler RecordHandler() =>
        new(_serviceOrders, _catalogServices, _parts, _unitOfWork);

    private RecordServiceOrderDiagnosisCommand Command(
        IReadOnlyList<DiagnosedServiceInput> services,
        IReadOnlyList<DiagnosedPartInput> parts) =>
        new(_serviceOrder.Id, "Pneus desalinhados.", services, parts);

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Commits { get; private set; }

        public bool IsInTransaction { get; private set; }

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            IsInTransaction = true;
            return Task.CompletedTask;
        }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            Commits++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeServiceOrderRepository(ServiceOrder serviceOrder, FakeUnitOfWork unitOfWork)
        : IServiceOrderRepository
    {
        public bool LockedInsideTransaction { get; private set; }

        public Task<ServiceOrder?> GetByIdWithDiagnosisAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == serviceOrder.Id ? serviceOrder : null);

        public Task<ServiceOrder?> GetByIdWithDiagnosisForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
        {
            LockedInsideTransaction = unitOfWork.IsInTransaction;
            return GetByIdWithDiagnosisAsync(id, cancellationToken);
        }

        public Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ServiceOrder>> GetByVehicleIdAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public void Add(ServiceOrder item) => throw new NotSupportedException();
    }

    private sealed class FakeCatalogServiceRepository(params CatalogService[] services) : ICatalogServiceRepository
    {
        public int Lookups { get; private set; }

        public Task<IReadOnlyList<CatalogService>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            Lookups++;
            return Task.FromResult<IReadOnlyList<CatalogService>>(services.Where(s => ids.Contains(s.Id)).ToList());
        }

        public void Add(CatalogService catalogService) => throw new NotSupportedException();

        public Task<bool> ExistsByNameAsync(string name, Guid? exceptId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CatalogService?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CatalogService?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<CatalogService>> GetAllActiveAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakePartConsumableRepository(params PartConsumable[] parts) : IPartConsumableRepository
    {
        public int Lookups { get; private set; }

        public Task<IReadOnlyList<PartConsumable>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            Lookups++;
            return Task.FromResult<IReadOnlyList<PartConsumable>>(parts.Where(p => ids.Contains(p.Id)).ToList());
        }

        public void Add(PartConsumable partConsumable) => throw new NotSupportedException();

        public Task<bool> ExistsByCodeAsync(string code, Guid? exceptId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PartConsumable?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PartConsumable?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<PartConsumable>> GetAllAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
