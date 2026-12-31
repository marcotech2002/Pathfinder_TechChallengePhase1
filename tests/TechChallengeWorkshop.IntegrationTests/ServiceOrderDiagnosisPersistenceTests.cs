using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Infrastructure.Persistence;
using TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class ServiceOrderDiagnosisPersistenceTests(MySqlIntegrationFixture fixture) : IAsyncLifetime
{
    private readonly User _responsible = new("Test User", $"it-{Guid.NewGuid():N}@example.test", "unused", UserRoleEnum.Attendant);
    private readonly Customer _customer = new("Cliente Diagnóstico", NewCpf(), "+5511987654321", $"it-{Guid.NewGuid():N}@example.test");
    private readonly CatalogService _alignment = new($"Alinhamento {Guid.NewGuid():N}", null, new Money(120.50m), 60);
    private readonly CatalogService _oilChange = new($"Troca de óleo {Guid.NewGuid():N}", null, new Money(80m), 30);
    private readonly PartConsumable _oil = new($"OLEO-{Guid.NewGuid():N}", "Óleo 5W30", null, PartConsumableTypeEnum.Consumable, new Money(45.90m));
    private readonly PartConsumable _filter = new($"FILTRO-{Guid.NewGuid():N}", "Filtro de óleo", null, PartConsumableTypeEnum.Part, new Money(32m));
    private Vehicle _vehicle = null!;
    private ServiceOrder _serviceOrder = null!;

    public async Task InitializeAsync()
    {
        _vehicle = new Vehicle(_customer.Id, new Plate(NewPlate()), "Fiat", "Uno", 2010);
        _serviceOrder = new ServiceOrder(_customer.Id, _vehicle, _responsible.Id);

        await using var db = fixture.CreateContext();
        db.AddRange(_responsible, _customer, _vehicle, _alignment, _oilChange, _oil, _filter, _serviceOrder);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = fixture.CreateContext();
        // The items go with the order (ON DELETE CASCADE)
        await db.ServiceOrders.Where(s => s.Id == _serviceOrder.Id).ExecuteDeleteAsync();
        await db.CatalogServices.Where(s => s.Id == _alignment.Id || s.Id == _oilChange.Id).ExecuteDeleteAsync();
        await db.PartsConsumables.Where(p => p.Id == _oil.Id || p.Id == _filter.Id).ExecuteDeleteAsync();
        await db.Vehicles.Where(v => v.Id == _vehicle.Id).ExecuteDeleteAsync();
        await db.Customers.Where(c => c.Id == _customer.Id).ExecuteDeleteAsync();
        await db.Users.Where(u => u.Id == _responsible.Id).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task RecordDiagnosis_AfterCommit_IsReadBackWithItsItems()
    {
        await RecordAsync(
            "Desgaste irregular dos pneus.",
            [new DiagnosedService(_alignment, 2)],
            [new DiagnosedPart(_oil, 3.125m)]);

        var reloaded = await FindAsync();

        Assert.NotNull(reloaded);
        Assert.Equal("Desgaste irregular dos pneus.", reloaded.Diagnosis);
        Assert.Equal(ServiceOrderStatusEnum.Received, reloaded.Status);

        var service = Assert.Single(reloaded.Services);
        Assert.Equal(_alignment.Id, service.CatalogServiceId);
        Assert.Equal(_serviceOrder.Id, service.ServiceOrderId);
        Assert.Equal(2, service.Quantity);
        Assert.Equal(new Money(120.50m), service.UnitPrice);
        Assert.Null(service.QuoteId);
        Assert.Equal(DateTimeKind.Utc, service.CreatedAt.Kind);

        var part = Assert.Single(reloaded.Parts);
        Assert.Equal(_oil.Id, part.PartConsumableId);
        Assert.Equal(new Quantity(3.125m), part.Quantity);
        Assert.Equal(new Money(45.90m), part.UnitPrice);
        Assert.Null(part.QuoteId);
    }

    [Fact]
    public async Task RecordDiagnosis_Again_DeletesTheReplacedItemsFromTheDatabase()
    {
        await RecordAsync("Primeira avaliação.", [new DiagnosedService(_alignment, 1)], [new DiagnosedPart(_oil, 1)]);

        await RecordAsync("Avaliação revisada.", [new DiagnosedService(_oilChange, 1)], [new DiagnosedPart(_filter, 2)]);

        var reloaded = await FindAsync();
        Assert.Equal("Avaliação revisada.", reloaded!.Diagnosis);
        Assert.Equal(_oilChange.Id, Assert.Single(reloaded.Services).CatalogServiceId);
        Assert.Equal(_filter.Id, Assert.Single(reloaded.Parts).PartConsumableId);

        await using var db = fixture.CreateContext();
        Assert.Equal(1, await db.Set<ServiceOrderServiceItem>().CountAsync(i => i.ServiceOrderId == _serviceOrder.Id));
        Assert.Equal(1, await db.Set<ServiceOrderPartItem>().CountAsync(i => i.ServiceOrderId == _serviceOrder.Id));
    }

    [Fact]
    public async Task GetByIdWithDiagnosisForUpdateAsync_WithUnknownId_ReturnsNull()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();

        Assert.Null(await new ServiceOrderRepository(db).GetByIdWithDiagnosisForUpdateAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByIdWithDiagnosisForUpdateAsync_MakesASecondWriterWaitAndSeeTheFirstDiagnosis()
    {
        await using var firstDb = fixture.CreateContext();
        var firstUnitOfWork = new UnitOfWork(firstDb);
        await firstUnitOfWork.BeginTransactionAsync();
        var firstOrder = await new ServiceOrderRepository(firstDb).GetByIdWithDiagnosisForUpdateAsync(_serviceOrder.Id);

        await using var secondDb = fixture.CreateContext();
        await using var secondTransaction = await secondDb.Database.BeginTransactionAsync();
        var secondRead = new ServiceOrderRepository(secondDb).GetByIdWithDiagnosisForUpdateAsync(_serviceOrder.Id);

        await Task.Delay(500);
        Assert.False(secondRead.IsCompleted);

        firstOrder!.RecordDiagnosis("Primeiro mecânico.", [new DiagnosedService(_alignment, 1)], []);
        await firstUnitOfWork.CommitAsync();

        var secondOrder = await secondRead.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("Primeiro mecânico.", secondOrder!.Diagnosis);
        Assert.Equal(_alignment.Id, Assert.Single(secondOrder.Services).CatalogServiceId);
    }

    [Fact]
    public async Task DeletingACatalogServiceInADiagnosis_IsRejectedAndKeepsTheItem()
    {
        await RecordAsync("Pneus.", [new DiagnosedService(_alignment, 1)], []);

        await using (var db = fixture.CreateContext())
        {
            db.CatalogServices.Remove(await db.CatalogServices.SingleAsync(s => s.Id == _alignment.Id));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        Assert.Single((await FindAsync())!.Services);
    }

    private async Task RecordAsync(
        string diagnosis,
        IReadOnlyCollection<DiagnosedService> services,
        IReadOnlyCollection<DiagnosedPart> parts)
    {
        await using var db = fixture.CreateContext();
        var unitOfWork = new UnitOfWork(db);
        await unitOfWork.BeginTransactionAsync();

        var serviceOrder = await new ServiceOrderRepository(db).GetByIdWithDiagnosisForUpdateAsync(_serviceOrder.Id);
        serviceOrder!.RecordDiagnosis(diagnosis, services, parts);

        await unitOfWork.CommitAsync();
    }

    private async Task<ServiceOrder?> FindAsync()
    {
        await using var db = fixture.CreateContext();
        return await new ServiceOrderRepository(db).GetByIdWithDiagnosisAsync(_serviceOrder.Id);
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
