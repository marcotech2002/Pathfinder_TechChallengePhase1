using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Infrastructure.Persistence;
using TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

namespace TechChallengeWorkshop.IntegrationTests;

// The existence checks run in MySQL, so the rules they repeat (ServiceOrder.IsOpen) are proven against the database
[Collection(MySqlIntegrationCollection.Name)]
public sealed class ServiceOrderVehicleQueriesPersistenceTests(MySqlIntegrationFixture fixture) : IAsyncLifetime
{
    private readonly User _responsible = new("Test User", $"it-{Guid.NewGuid():N}@example.test", "unused", UserRoleEnum.Attendant);
    private readonly Customer _customer = new("Cliente Consultas", NewCpf(), "+5511987654321", $"it-{Guid.NewGuid():N}@example.test");
    private readonly List<Vehicle> _vehicles = [];
    private readonly List<ServiceOrder> _serviceOrders = [];

    public async Task InitializeAsync()
    {
        await using var db = fixture.CreateContext();
        db.AddRange(_responsible, _customer);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = fixture.CreateContext();
        var serviceOrderIds = _serviceOrders.Select(s => s.Id).ToList();
        var vehicleIds = _vehicles.Select(v => v.Id).ToList();
        await db.ServiceOrders.Where(s => serviceOrderIds.Contains(s.Id)).ExecuteDeleteAsync();
        await db.Vehicles.Where(v => vehicleIds.Contains(v.Id)).ExecuteDeleteAsync();
        await db.Customers.Where(c => c.Id == _customer.Id).ExecuteDeleteAsync();
        await db.Users.Where(u => u.Id == _responsible.Id).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task AVehicleWithoutOrders_HasNoOrderAndNoOpenOrder()
    {
        var vehicle = await SaveVehicleAsync();

        await using var db = fixture.CreateContext();
        var repository = new ServiceOrderRepository(db);
        Assert.False(await repository.ExistsByVehicleIdAsync(vehicle.Id));
        Assert.False(await repository.HasOpenServiceOrderAsync(vehicle.Id));
    }

    [Theory]
    [InlineData(ServiceOrderStatusEnum.Received)]
    [InlineData(ServiceOrderStatusEnum.UnderDiagnosis)]
    [InlineData(ServiceOrderStatusEnum.AwaitingApproval)]
    [InlineData(ServiceOrderStatusEnum.InProgress)]
    [InlineData(ServiceOrderStatusEnum.Paused)]
    [InlineData(ServiceOrderStatusEnum.Completed)]
    public async Task AnOrderNotYetDelivered_IsOpen(ServiceOrderStatusEnum status)
    {
        var vehicle = await SaveVehicleAsync();
        await SaveServiceOrderAsync(vehicle, status);

        await using var db = fixture.CreateContext();
        var repository = new ServiceOrderRepository(db);
        Assert.True(await repository.ExistsByVehicleIdAsync(vehicle.Id));
        Assert.True(await repository.HasOpenServiceOrderAsync(vehicle.Id));
    }

    [Fact]
    public async Task ADeliveredOrder_StillCountsAsHistoryButIsNotOpen()
    {
        var vehicle = await SaveVehicleAsync();
        await SaveServiceOrderAsync(vehicle, ServiceOrderStatusEnum.Delivered);

        await using var db = fixture.CreateContext();
        var repository = new ServiceOrderRepository(db);
        Assert.True(await repository.ExistsByVehicleIdAsync(vehicle.Id));
        Assert.False(await repository.HasOpenServiceOrderAsync(vehicle.Id));
    }

    [Fact]
    public async Task TheOrdersOfAnotherVehicle_AreNotCounted()
    {
        var vehicle = await SaveVehicleAsync();
        await SaveServiceOrderAsync(await SaveVehicleAsync(), ServiceOrderStatusEnum.Received);

        await using var db = fixture.CreateContext();
        var repository = new ServiceOrderRepository(db);
        Assert.False(await repository.ExistsByVehicleIdAsync(vehicle.Id));
        Assert.False(await repository.HasOpenServiceOrderAsync(vehicle.Id));
    }

    [Fact]
    public async Task CustomerExistsAsync_TellsWhetherTheCustomerIsStored()
    {
        await using var db = fixture.CreateContext();
        var repository = new CustomerRepository(db);

        Assert.True(await repository.ExistsAsync(_customer.Id, CancellationToken.None));
        Assert.False(await repository.ExistsAsync(Guid.NewGuid(), CancellationToken.None));
    }

    private async Task<Vehicle> SaveVehicleAsync()
    {
        var vehicle = new Vehicle(_customer.Id, new Plate(NewPlate()), "Fiat", "Uno", 2010);
        _vehicles.Add(vehicle);

        await using var db = fixture.CreateContext();
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();
        return vehicle;
    }

    // No use case moves an order to every status yet, so the status is set straight in the table
    private async Task SaveServiceOrderAsync(Vehicle vehicle, ServiceOrderStatusEnum status)
    {
        var serviceOrder = new ServiceOrder(_customer.Id, vehicle, _responsible.Id);
        _serviceOrders.Add(serviceOrder);

        await using var db = fixture.CreateContext();
        new ServiceOrderRepository(db).Add(serviceOrder);
        await new UnitOfWork(db).CommitAsync();
        await db.Database.ExecuteSqlAsync(
            $"UPDATE service_orders SET status = {(int)status} WHERE id = {serviceOrder.Id}");
    }

    private static string NewPlate()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        char Letter() => letters[Random.Shared.Next(letters.Length)];
        char Digit() => (char)('0' + Random.Shared.Next(10));

        return string.Concat(Letter(), Letter(), Letter(), Digit(), Letter(), Digit(), Digit());
    }

    private static Document NewCpf()
    {
        var digits = Random.Shared.Next(100_000_000, 1_000_000_000).ToString(CultureInfo.InvariantCulture);
        var first = CheckDigit(digits, [10, 9, 8, 7, 6, 5, 4, 3, 2]);
        var second = CheckDigit(digits + first, [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);

        return new Document($"{digits}{first}{second}", DocumentTypeEnum.CPF);
    }

    private static int CheckDigit(string digits, int[] weights)
    {
        var remainder = digits.Select((digit, index) => (digit - '0') * weights[index]).Sum() % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
