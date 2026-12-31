using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.ServiceOrders.ChangeServiceOrderStatus;
using TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderById;
using TechChallengeWorkshop.Application.Features.ServiceOrders.OpenServiceOrder;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.ServiceOrderUnitTests;

public class ServiceOrderHandlersTests
{
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeServiceOrderRepository _serviceOrders;
    private readonly Customer _customer = NewCustomer("52998224725");
    private readonly Customer _otherCustomer = NewCustomer("11144477735");
    private readonly User _user = new("Ana", "ana@oficina.com", "hash", UserRoleEnum.Attendant);
    private readonly Vehicle _vehicle;

    public ServiceOrderHandlersTests()
    {
        _serviceOrders = new(_unitOfWork);
        _vehicle = new(_customer.Id, new Plate("ABC1234"), "Fiat", "Uno", 2010);
    }

    [Fact]
    public async Task Open_WithValidCommand_PersistsTheServiceOrder()
    {
        var result = await OpenAsync(_customer.Id, _vehicle.Id, _user.Id);

        var saved = Assert.Single(_serviceOrders.Items);
        Assert.Equal(saved.Id, result.Id);
        Assert.Equal(_customer.Id, result.CustomerId);
        Assert.Equal(_vehicle.Id, result.VehicleId);
        Assert.Equal(_user.Id, result.ResponsibleId);
        Assert.Equal(ServiceOrderStatusEnum.Received, result.Status);
        Assert.Equal(saved.OpenedAt, result.OpenedAt);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Open_WithUnknownCustomer_ThrowsAndDoesNotPersist()
    {
        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => OpenAsync(Guid.NewGuid(), _vehicle.Id, _user.Id));

        Assert.StartsWith("CustomerId:", exception.Message);
        AssertNothingWasSaved();
    }

    [Fact]
    public async Task Open_WithUnknownVehicle_ThrowsAndDoesNotPersist()
    {
        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => OpenAsync(_customer.Id, Guid.NewGuid(), _user.Id));

        Assert.StartsWith("VehicleId:", exception.Message);
        AssertNothingWasSaved();
    }

    [Fact]
    public async Task Open_WithVehicleOfAnotherCustomer_ThrowsAndDoesNotPersist()
    {
        await Assert.ThrowsAsync<VehicleNotOwnedByCustomerException>(
            () => OpenAsync(_otherCustomer.Id, _vehicle.Id, _user.Id));

        AssertNothingWasSaved();
    }

    [Fact]
    public async Task Open_WithUnknownUser_ThrowsAndDoesNotPersist()
    {
        await Assert.ThrowsAsync<ValidationException>(() => OpenAsync(_customer.Id, _vehicle.Id, Guid.NewGuid()));

        AssertNothingWasSaved();
    }

    [Fact]
    public async Task Open_WithInactiveUser_ThrowsAndDoesNotPersist()
    {
        _user.Deactivate();

        await Assert.ThrowsAsync<ValidationException>(() => OpenAsync(_customer.Id, _vehicle.Id, _user.Id));

        AssertNothingWasSaved();
    }

    [Fact]
    public async Task Open_WhenTheVehicleAlreadyHasAnOpenServiceOrder_ThrowsConflictAndDoesNotPersist()
    {
        await OpenAsync(_customer.Id, _vehicle.Id, _user.Id);

        await Assert.ThrowsAsync<VehicleWithOpenServiceOrderException>(
            () => OpenAsync(_customer.Id, _vehicle.Id, _user.Id));

        Assert.Single(_serviceOrders.Items);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task GetById_ReturnsTheServiceOrderOrNull()
    {
        var opened = await OpenAsync(_customer.Id, _vehicle.Id, _user.Id);
        var handler = new GetServiceOrderByIdHandler(_serviceOrders);

        Assert.Equal(opened, await handler.HandleAsync(opened.Id));
        Assert.Null(await handler.HandleAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ChangeStatus_WithAllowedTransition_UpdatesTheOrderAndCommits()
    {
        var opened = await OpenAsync(_customer.Id, _vehicle.Id, _user.Id);

        var result = await ChangeStatusAsync(opened.Id, ServiceOrderStatusEnum.UnderDiagnosis, _user.Id);

        Assert.Equal(opened with { Status = ServiceOrderStatusEnum.UnderDiagnosis }, result);
        Assert.Equal(2, _serviceOrders.Items.Single().StatusHistory.Count);
        Assert.Equal(2, _unitOfWork.Commits);
    }

    [Fact]
    public async Task ChangeStatus_WithTransitionNotAllowed_ThrowsConflictAndDoesNotCommit()
    {
        var opened = await OpenAsync(_customer.Id, _vehicle.Id, _user.Id);

        var exception = await Assert.ThrowsAsync<ServiceOrderStatusConflictException>(
            () => ChangeStatusAsync(opened.Id, ServiceOrderStatusEnum.Delivered, _user.Id));

        Assert.Equal("A ordem de serviço não pode passar de Recebida para Entregue.", exception.Message);

        AssertStillReceived();
    }

    [Fact]
    public async Task ChangeStatus_WithUnknownServiceOrder_ReturnsNull()
    {
        Assert.Null(await ChangeStatusAsync(Guid.NewGuid(), ServiceOrderStatusEnum.UnderDiagnosis, _user.Id));
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChangeStatus_WithUnknownOrInactiveUser_ThrowsAndDoesNotCommit(bool inactive)
    {
        var opened = await OpenAsync(_customer.Id, _vehicle.Id, _user.Id);
        if (inactive)
            _user.Deactivate();

        await Assert.ThrowsAsync<ValidationException>(() => ChangeStatusAsync(
            opened.Id,
            ServiceOrderStatusEnum.UnderDiagnosis,
            inactive ? _user.Id : Guid.NewGuid()));

        AssertStillReceived();
    }

    private Task<Application.Features.ServiceOrders.ServiceOrderResult?> ChangeStatusAsync(
        Guid serviceOrderId,
        ServiceOrderStatusEnum status,
        Guid responsibleId) =>
        new ChangeServiceOrderStatusHandler(_serviceOrders, new FakeUserRepository(_user), _unitOfWork)
            .HandleAsync(new(serviceOrderId, status, responsibleId));

    private void AssertStillReceived()
    {
        var serviceOrder = Assert.Single(_serviceOrders.Items);
        Assert.Equal(ServiceOrderStatusEnum.Received, serviceOrder.Status);
        Assert.Single(serviceOrder.StatusHistory);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    private Task<Application.Features.ServiceOrders.ServiceOrderResult> OpenAsync(
        Guid customerId,
        Guid vehicleId,
        Guid responsibleId) =>
        new OpenServiceOrderHandler(
            _serviceOrders,
            new FakeCustomerRepository(_customer, _otherCustomer),
            new FakeVehicleRepository(_vehicle, _unitOfWork),
            new FakeUserRepository(_user),
            _unitOfWork).HandleAsync(new(customerId, vehicleId, responsibleId));

    private void AssertNothingWasSaved()
    {
        Assert.Empty(_serviceOrders.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    private static Customer NewCustomer(string cpf) =>
        new("Cliente Teste", new Document(cpf, DocumentTypeEnum.CPF), "+5511987654321", "cliente@example.test");

    private sealed class FakeServiceOrderRepository(FakeUnitOfWork unitOfWork) : IServiceOrderRepository
    {
        public List<ServiceOrder> Items { get; } = [];

        public Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(s => s.Id == id));

        public Task<ServiceOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Assert.True(unitOfWork.IsInTransaction);
            return GetByIdAsync(id, cancellationToken);
        }

        public Task<IReadOnlyList<ServiceOrder>> GetByVehicleIdAsync(
            Guid vehicleId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ServiceOrder>>(Items.Where(s => s.VehicleId == vehicleId).ToArray());

        public void Add(ServiceOrder serviceOrder) => Items.Add(serviceOrder);
    }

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

    private sealed class FakeUserRepository(User user) : IUserRepository
    {
        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == user.Id ? user : null);

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeVehicleRepository(Vehicle vehicle, FakeUnitOfWork unitOfWork) : IVehicleRepository
    {
        public Task<Vehicle?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == vehicle.Id ? vehicle : null);

        public Task<Vehicle?> GetByIdWithLockAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Assert.True(unitOfWork.IsInTransaction);
            return GetByIdAsync(id, cancellationToken);
        }

        public Task<IReadOnlyList<Vehicle>> GetAllAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> ExistsByLicensePlateAsync(
            Plate licensePlate,
            Guid? exceptVehicleId = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public void Add(Vehicle item) => throw new NotSupportedException();

        public void Delete(Vehicle item) => throw new NotSupportedException();
    }

    private sealed class FakeCustomerRepository(params Customer[] customers) : ICustomerRepository
    {
        public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(customers.SingleOrDefault(c => c.Id == id));

        public Task<Customer?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> ExistsByDocumentAsync(
            DocumentTypeEnum documentType,
            string documentNumber,
            CancellationToken cancellationToken,
            Guid? excludedCustomerId = null) => throw new NotSupportedException();

        public Task<List<Customer>> GetAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task AddAsync(Customer customer, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task SaveChangesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
