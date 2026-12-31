using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Features.Tracking;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Infrastructure.Identity;
using TechChallengeWorkshop.Infrastructure.Persistence;
using TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class ServiceOrderTrackingTokenPersistenceTests(MySqlIntegrationFixture fixture) : IAsyncLifetime
{
    private readonly TrackingTokenService _tokens = new();
    private readonly User _responsible = new("Test User", $"it-{Guid.NewGuid():N}@example.test", "unused", UserRoleEnum.Attendant);
    private readonly Customer _customer = new("Cliente Token", NewCpf(), "+5511987654321", $"it-{Guid.NewGuid():N}@example.test");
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
    public async Task GetTrackingByTokenHashAsync_FindsOnlyTheOrderOfThatToken()
    {
        var firstToken = _tokens.Generate();
        var secondToken = _tokens.Generate();
        var first = await SaveAsync(firstToken.Hash);
        var second = await SaveAsync(secondToken.Hash);

        Assert.Equal(first.Id, (await FindByHashAsync(firstToken.Hash))!.ServiceOrderId);
        Assert.Equal(second.Id, (await FindByHashAsync(secondToken.Hash))!.ServiceOrderId);
        Assert.Null(await FindByHashAsync(_tokens.Generate().Hash));
    }

    [Fact]
    public async Task GetTrackingByTokenHashAsync_ReturnsTheTrackingDataWithTheVehicle()
    {
        var token = _tokens.Generate();
        var serviceOrder = await SaveAsync(token.Hash);

        var tracking = await FindByHashAsync(token.Hash);

        Assert.Equal(serviceOrder.Id, tracking!.ServiceOrderId);
        Assert.Equal(ServiceOrderStatusEnum.Received, tracking.Status);
        Assert.Equal(serviceOrder.OpenedAt, tracking.OpenedAt, TimeSpan.FromMilliseconds(1));
        Assert.Equal(DateTimeKind.Utc, tracking.OpenedAt.Kind);
        Assert.Equal("Fiat", tracking.VehicleBrand);
        Assert.Equal("Uno", tracking.VehicleModel);
    }

    [Fact]
    public async Task TheDatabaseStoresOnlyTheHash()
    {
        var token = _tokens.Generate();
        var serviceOrder = await SaveAsync(token.Hash);

        await using var db = fixture.CreateContext();
        var stored = await db.Database
            .SqlQuery<string>($"SELECT tracking_token_hash AS Value FROM service_orders WHERE id = {serviceOrder.Id}")
            .SingleAsync();
        Assert.Equal(token.Hash, stored);
        Assert.Equal(0, await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM service_orders WHERE tracking_token_hash = {token.Value}")
            .SingleAsync());
    }

    [Fact]
    public async Task AssigningANewToken_MakesThePreviousOneFindNothing()
    {
        var oldToken = _tokens.Generate();
        var newToken = _tokens.Generate();
        var serviceOrder = await SaveAsync(oldToken.Hash);

        await using (var db = fixture.CreateContext())
        {
            var tracked = await new ServiceOrderRepository(db).GetByIdForUpdateAsync(serviceOrder.Id);
            tracked!.AssignTrackingToken(newToken.Hash);
            await new UnitOfWork(db).CommitAsync();
        }

        Assert.Null(await FindByHashAsync(oldToken.Hash));
        Assert.Equal(serviceOrder.Id, (await FindByHashAsync(newToken.Hash))!.ServiceOrderId);
    }

    [Fact]
    public async Task TheSameHashOnTwoOrders_IsRejectedByTheUniqueIndex()
    {
        var token = _tokens.Generate();
        await SaveAsync(token.Hash);

        await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(token.Hash));
    }

    [Fact]
    public async Task SeveralOrdersWithoutToken_AreAllowed()
    {
        await SaveAsync(null);
        await SaveAsync(null);

        await using var db = fixture.CreateContext();
        var ids = _serviceOrders.Select(s => s.Id).ToList();
        Assert.Equal(2, await db.ServiceOrders.CountAsync(s => ids.Contains(s.Id) && s.TrackingTokenHash == null));
    }

    // Each order gets its own vehicle: a vehicle can have only one open order
    private async Task<ServiceOrder> SaveAsync(string? tokenHash)
    {
        var vehicle = new Vehicle(_customer.Id, new Plate(NewPlate()), "Fiat", "Uno", 2010);
        var serviceOrder = new ServiceOrder(_customer.Id, vehicle, _responsible.Id);
        if (tokenHash is not null)
            serviceOrder.AssignTrackingToken(tokenHash);
        _vehicles.Add(vehicle);
        _serviceOrders.Add(serviceOrder);

        await using var db = fixture.CreateContext();
        db.Vehicles.Add(vehicle);
        new ServiceOrderRepository(db).Add(serviceOrder);
        await new UnitOfWork(db).CommitAsync();
        return serviceOrder;
    }

    private async Task<TrackingResult?> FindByHashAsync(string tokenHash)
    {
        await using var db = fixture.CreateContext();
        return await new ServiceOrderRepository(db).GetTrackingByTokenHashAsync(tokenHash);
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
