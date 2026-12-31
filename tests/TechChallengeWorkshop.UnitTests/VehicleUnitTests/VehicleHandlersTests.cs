using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.DeleteVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.GetVehicleById;
using TechChallengeWorkshop.Application.Features.Vehicles.UpdateVehicle;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.VehicleUnitTests;

public class VehicleHandlersTests
{
    private readonly FakeVehicleRepository _vehicles;
    private readonly FakeServiceOrderRepository _serviceOrders = new();
    private readonly FakeCustomerRepository _customers = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly Customer _customer = new(
        "Cliente Teste",
        new Document("52998224725", DocumentTypeEnum.CPF),
        "+5511987654321",
        "cliente@example.test");

    public VehicleHandlersTests()
    {
        _vehicles = new(_unitOfWork);
        _customers.Items.Add(_customer);
    }

    private CreateVehicleHandler CreateHandler() => new(_vehicles, _customers, _unitOfWork);

    [Fact]
    public async Task Create_WithValidCommand_NormalizesThePlateAndCommitsOnce()
    {
        var result = await CreateHandler().HandleAsync(new(_customer.Id, "abc-1234", "Fiat", "Uno", 2010));

        var saved = Assert.Single(_vehicles.Items);
        Assert.Equal(saved.Id, result.Id);
        Assert.Equal(_customer.Id, result.CustomerId);
        Assert.Equal("ABC1234", result.LicensePlate);
        Assert.Equal("Fiat", result.Brand);
        Assert.Equal("Uno", result.Model);
        Assert.Equal(2010, result.Year);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Create_WithUnknownCustomer_ThrowsValidationAndDoesNotPersist()
    {
        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => CreateHandler().HandleAsync(new(Guid.NewGuid(), "ABC1234", "Fiat", "Uno", 2010)));

        Assert.StartsWith("CustomerId:", exception.Message);
        Assert.Empty(_vehicles.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Create_WithPlateAlreadyRegisteredInAnotherFormat_ThrowsConflictAndDoesNotPersist()
    {
        _vehicles.Items.Add(new Vehicle(_customer.Id, new Plate("ABC1234"), "Fiat", "Uno", 2010));

        await Assert.ThrowsAsync<VehicleConflictException>(
            () => CreateHandler().HandleAsync(new(_customer.Id, "abc-1234", "VW", "Gol", 2015)));

        Assert.Single(_vehicles.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Create_WithInvalidDomainData_ThrowsBeforeTouchingTheRepositories()
    {
        await Assert.ThrowsAsync<InvalidPlateException>(
            () => CreateHandler().HandleAsync(new(_customer.Id, "INVALIDA", "Fiat", "Uno", 2010)));

        Assert.Equal(0, _customers.Lookups);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_KeepingItsOwnPlate_DoesNotConflict()
    {
        var vehicle = AddVehicle("ABC1234");
        var handler = new UpdateVehicleHandler(_vehicles, _unitOfWork);

        var result = await handler.HandleAsync(new(vehicle.Id, "ABC-1234", "Fiat", "Uno Mille", 2011));

        Assert.NotNull(result);
        Assert.Equal("Uno Mille", result.Model);
        Assert.Equal(2011, result.Year);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_ToAPlateOfAnotherVehicle_ThrowsConflictAndDoesNotCommit()
    {
        AddVehicle("ABC1234");
        var vehicle = AddVehicle("XYZ9A87");
        var handler = new UpdateVehicleHandler(_vehicles, _unitOfWork);

        await Assert.ThrowsAsync<VehicleConflictException>(
            () => handler.HandleAsync(new(vehicle.Id, "abc1234", "VW", "Gol", 2015)));

        Assert.Equal(new Plate("XYZ9A87"), vehicle.LicensePlate);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_WithUnknownId_ReturnsNullAndDoesNotCommit()
    {
        var handler = new UpdateVehicleHandler(_vehicles, _unitOfWork);

        var result = await handler.HandleAsync(new(Guid.NewGuid(), "ABC1234", "Fiat", "Uno", 2010));

        Assert.Null(result);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Delete_ExistingVehicle_RemovesAndCommits()
    {
        var vehicle = AddVehicle("ABC1234");
        var handler = new DeleteVehicleHandler(_vehicles, _serviceOrders, _unitOfWork);

        Assert.True(await handler.HandleAsync(vehicle.Id));

        Assert.Empty(_vehicles.Items);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Theory]
    [InlineData(ServiceOrderStatusEnum.Received)]
    [InlineData(ServiceOrderStatusEnum.Delivered)]
    public async Task Delete_WithServiceOrders_ThrowsConflictAndKeepsTheVehicle(ServiceOrderStatusEnum status)
    {
        var vehicle = AddVehicle("ABC1234");
        var serviceOrder = new ServiceOrder(vehicle.CustomerId, vehicle, Guid.NewGuid());
        typeof(ServiceOrder).GetProperty(nameof(ServiceOrder.Status))!.SetValue(serviceOrder, status);
        _serviceOrders.Items.Add(serviceOrder);
        var handler = new DeleteVehicleHandler(_vehicles, _serviceOrders, _unitOfWork);

        await Assert.ThrowsAsync<VehicleWithServiceOrdersException>(() => handler.HandleAsync(vehicle.Id));

        Assert.Single(_vehicles.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Delete_WithUnknownId_ReturnsFalseAndDoesNotCommit()
    {
        var handler = new DeleteVehicleHandler(_vehicles, _serviceOrders, _unitOfWork);

        Assert.False(await handler.HandleAsync(Guid.NewGuid()));
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task GetById_ReturnsTheVehicleOrNull()
    {
        var vehicle = AddVehicle("ABC1234");
        var handler = new GetVehicleByIdHandler(_vehicles);

        Assert.Equal(vehicle.Id, (await handler.HandleAsync(vehicle.Id))?.Id);
        Assert.Null(await handler.HandleAsync(Guid.NewGuid()));
    }

    private Vehicle AddVehicle(string plate)
    {
        var vehicle = new Vehicle(_customer.Id, new Plate(plate), "Fiat", "Uno", 2010);
        _vehicles.Items.Add(vehicle);
        return vehicle;
    }

    private sealed class FakeServiceOrderRepository : IServiceOrderRepository
    {
        public List<ServiceOrder> Items { get; } = [];

        public Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Application.Features.Tracking.TrackingResult?> GetTrackingByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> ExistsByVehicleIdAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(s => s.VehicleId == vehicleId));

        public Task<bool> HasOpenServiceOrderAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(s => s.VehicleId == vehicleId && s.IsOpen));

        public void Add(ServiceOrder serviceOrder) => Items.Add(serviceOrder);
    }

    private sealed class FakeVehicleRepository(FakeUnitOfWork unitOfWork) : IVehicleRepository
    {
        public List<Vehicle> Items { get; } = [];

        public Task<Vehicle?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(v => v.Id == id));

        public Task<Vehicle?> GetByIdWithLockAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Assert.True(unitOfWork.IsInTransaction);
            return GetByIdAsync(id, cancellationToken);
        }

        public Task<IReadOnlyList<Vehicle>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Vehicle>>(Items.ToArray());

        public Task<bool> ExistsByLicensePlateAsync(
            Plate licensePlate,
            Guid? exceptVehicleId = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(v => v.LicensePlate == licensePlate && v.Id != exceptVehicleId));

        public void Add(Vehicle vehicle) => Items.Add(vehicle);

        public void Delete(Vehicle vehicle) => Items.Remove(vehicle);
    }

    private sealed class FakeCustomerRepository : ICustomerRepository
    {
        public List<Customer> Items { get; } = [];

        public int Lookups { get; private set; }

        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
        {
            Lookups++;
            return Task.FromResult(Items.Any(c => c.Id == id));
        }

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
}
