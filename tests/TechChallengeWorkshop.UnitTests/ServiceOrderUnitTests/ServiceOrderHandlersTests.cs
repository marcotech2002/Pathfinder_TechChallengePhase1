using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.ServiceOrders;
using TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderById;
using TechChallengeWorkshop.Application.Features.ServiceOrders.OpenServiceOrder;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Application.Interfaces.Security;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.ServiceOrderUnitTests;

public class ServiceOrderHandlersTests
{
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeServiceOrderRepository _serviceOrders = new();
    private readonly Customer _customer = NewCustomer("52998224725");
    private readonly Customer _otherCustomer = NewCustomer("11144477735");
    private readonly User _user = new("Ana", "ana@oficina.com", "hash", UserRoleEnum.Attendant);
    private readonly Vehicle _vehicle;

    public ServiceOrderHandlersTests() =>
        _vehicle = new(_customer.Id, new Plate("ABC1234"), "Fiat", "Uno", 2010);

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

    // Issue #27: every order opened gets a token; only its hash is kept and the token is returned once
    [Fact]
    public async Task Open_IssuesATrackingTokenAndKeepsOnlyItsHash()
    {
        var opened = await OpenWithTokenAsync(_customer.Id, _vehicle.Id, _user.Id);

        var saved = Assert.Single(_serviceOrders.Items);
        Assert.Equal(FakeTrackingTokenService.Token, opened.TrackingToken);
        Assert.Equal(FakeTrackingTokenService.TokenHash, saved.TrackingTokenHash);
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

    private async Task<ServiceOrderResult> OpenAsync(
        Guid customerId,
        Guid vehicleId,
        Guid responsibleId) =>
        (await OpenWithTokenAsync(customerId, vehicleId, responsibleId)).ServiceOrder;

    private Task<OpenedServiceOrderResult> OpenWithTokenAsync(
        Guid customerId,
        Guid vehicleId,
        Guid responsibleId) =>
        new OpenServiceOrderHandler(
            _serviceOrders,
            new FakeCustomerRepository(_customer, _otherCustomer),
            new FakeVehicleRepository(_vehicle, _unitOfWork),
            new FakeUserRepository(_user),
            new FakeTrackingTokenService(),
            _unitOfWork).HandleAsync(new(customerId, vehicleId, responsibleId));

    private void AssertNothingWasSaved()
    {
        Assert.Empty(_serviceOrders.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    private static Customer NewCustomer(string cpf) =>
        new("Cliente Teste", new Document(cpf, DocumentTypeEnum.CPF), "+5511987654321", "cliente@example.test");

    private sealed class FakeServiceOrderRepository : IServiceOrderRepository
    {
        public List<ServiceOrder> Items { get; } = [];

        public Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(s => s.Id == id));

        public Task<Application.Features.Tracking.TrackingResult?> GetTrackingByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(s => s.Id == id));

        public Task<bool> ExistsByVehicleIdAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(s => s.VehicleId == vehicleId));

        public Task<bool> HasOpenServiceOrderAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(s => s.VehicleId == vehicleId && s.IsOpen));

        public void Add(ServiceOrder serviceOrder) => Items.Add(serviceOrder);
    }

    private sealed class FakeTrackingTokenService : ITrackingTokenService
    {
        public const string Token = "token-de-teste";
        public const string TokenHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

        public TrackingToken Generate() => new(Token, TokenHash);

        public string Hash(string token) => throw new NotSupportedException();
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
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(customers.Any(c => c.Id == id));

        public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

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
