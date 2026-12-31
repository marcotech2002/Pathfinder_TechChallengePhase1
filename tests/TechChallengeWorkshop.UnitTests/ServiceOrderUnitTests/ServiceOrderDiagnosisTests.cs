using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.ServiceOrderUnitTests;

public class ServiceOrderDiagnosisTests
{
    private readonly ServiceOrder _serviceOrder;
    private readonly CatalogService _alignment = new("Alinhamento", null, new Money(120.50m), 60);
    private readonly CatalogService _oilChange = new("Troca de óleo", null, new Money(80m), 30);
    private readonly PartConsumable _oil = new("OLEO-5W30", "Óleo 5W30", null, PartConsumableTypeEnum.Consumable, new Money(45.90m));
    private readonly PartConsumable _filter = new("FILTRO-01", "Filtro de óleo", null, PartConsumableTypeEnum.Part, new Money(32m));

    public ServiceOrderDiagnosisTests()
    {
        var customerId = Guid.NewGuid();
        var vehicle = new Vehicle(customerId, new Plate("ABC1234"), "Fiat", "Uno", 2010);
        _serviceOrder = new ServiceOrder(customerId, vehicle, Guid.NewGuid());
    }

    [Fact]
    public void RecordDiagnosis_WithServicesAndParts_LinksTheItemsToTheOrderWithTheCatalogPrices()
    {
        var before = DateTime.UtcNow;

        _serviceOrder.RecordDiagnosis(
            "  Desgaste irregular dos pneus e óleo vencido.  ",
            [new DiagnosedService(_alignment, 1), new DiagnosedService(_oilChange, 2)],
            [new DiagnosedPart(_oil, 3.5m)]);

        Assert.Equal("Desgaste irregular dos pneus e óleo vencido.", _serviceOrder.Diagnosis);

        Assert.Equal(2, _serviceOrder.Services.Count);
        var alignment = _serviceOrder.Services.Single(item => item.CatalogServiceId == _alignment.Id);
        Assert.Equal(_serviceOrder.Id, alignment.ServiceOrderId);
        Assert.Equal(1, alignment.Quantity);
        Assert.Equal(120.50m, alignment.UnitPrice.Amount);
        Assert.Null(alignment.QuoteId);
        Assert.InRange(alignment.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(2, _serviceOrder.Services.Single(item => item.CatalogServiceId == _oilChange.Id).Quantity);

        var oil = Assert.Single(_serviceOrder.Parts);
        Assert.Equal(_serviceOrder.Id, oil.ServiceOrderId);
        Assert.Equal(_oil.Id, oil.PartConsumableId);
        Assert.Equal(3.5m, oil.Quantity.Value);
        Assert.Equal(45.90m, oil.UnitPrice.Amount);
        Assert.Null(oil.QuoteId);
    }

    [Fact]
    public void RecordDiagnosis_DoesNotChangeTheStatus()
    {
        _serviceOrder.RecordDiagnosis("Barulho na suspensão.", [new DiagnosedService(_alignment, 1)], []);

        Assert.Equal(ServiceOrderStatusEnum.Received, _serviceOrder.Status);
    }

    [Fact]
    public void RecordDiagnosis_WithOnlyParts_IsAccepted()
    {
        _serviceOrder.RecordDiagnosis("Filtro saturado.", [], [new DiagnosedPart(_filter, 1)]);

        Assert.Empty(_serviceOrder.Services);
        Assert.Single(_serviceOrder.Parts);
    }

    [Fact]
    public void RecordDiagnosis_Again_ReplacesThePreviousDiagnosisAndItems()
    {
        _serviceOrder.RecordDiagnosis("Primeira avaliação.", [new DiagnosedService(_alignment, 1)], [new DiagnosedPart(_oil, 1)]);

        _serviceOrder.RecordDiagnosis("Avaliação revisada.", [new DiagnosedService(_oilChange, 1)], []);

        Assert.Equal("Avaliação revisada.", _serviceOrder.Diagnosis);
        Assert.Equal(_oilChange.Id, Assert.Single(_serviceOrder.Services).CatalogServiceId);
        Assert.Empty(_serviceOrder.Parts);
    }

    [Fact]
    public void RecordDiagnosis_KeepsThePriceCopiedEvenIfTheCatalogChangesLater()
    {
        _serviceOrder.RecordDiagnosis("Pneus desalinhados.", [new DiagnosedService(_alignment, 1)], []);

        _alignment.Update("Alinhamento", null, new Money(999m), 60);

        Assert.Equal(120.50m, Assert.Single(_serviceOrder.Services).UnitPrice.Amount);
    }

    [Fact]
    public void RecordDiagnosis_UnderDiagnosis_IsAccepted()
    {
        SetStatus(ServiceOrderStatusEnum.UnderDiagnosis);

        _serviceOrder.RecordDiagnosis("Freio gasto.", [new DiagnosedService(_alignment, 1)], []);

        Assert.True(_serviceOrder.CanRecordDiagnosis);
        Assert.Single(_serviceOrder.Services);
    }

    [Theory]
    [InlineData(ServiceOrderStatusEnum.AwaitingApproval)]
    [InlineData(ServiceOrderStatusEnum.InProgress)]
    [InlineData(ServiceOrderStatusEnum.Paused)]
    [InlineData(ServiceOrderStatusEnum.Completed)]
    [InlineData(ServiceOrderStatusEnum.Delivered)]
    public void RecordDiagnosis_AfterTheDiagnosisStage_ThrowsAndKeepsTheOrderUnchanged(ServiceOrderStatusEnum status)
    {
        SetStatus(status);

        Assert.False(_serviceOrder.CanRecordDiagnosis);
        Assert.Throws<ServiceOrderDiagnosisNotAllowedException>(
            () => _serviceOrder.RecordDiagnosis("Freio gasto.", [new DiagnosedService(_alignment, 1)], []));
        AssertNoDiagnosis();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RecordDiagnosis_WithoutText_Throws(string? diagnosis)
    {
        Assert.Throws<EmptyServiceOrderDiagnosisException>(
            () => _serviceOrder.RecordDiagnosis(diagnosis!, [new DiagnosedService(_alignment, 1)], []));
        AssertNoDiagnosis();
    }

    [Fact]
    public void RecordDiagnosis_AtTheLengthLimit_IsAccepted()
    {
        _serviceOrder.RecordDiagnosis(new string('a', ServiceOrder.DiagnosisMaxLength), [new DiagnosedService(_alignment, 1)], []);

        Assert.Equal(ServiceOrder.DiagnosisMaxLength, _serviceOrder.Diagnosis!.Length);
    }

    [Fact]
    public void RecordDiagnosis_AboveTheLengthLimit_Throws()
    {
        Assert.Throws<ServiceOrderDiagnosisTooLongException>(
            () => _serviceOrder.RecordDiagnosis(
                new string('a', ServiceOrder.DiagnosisMaxLength + 1), [new DiagnosedService(_alignment, 1)], []));
        AssertNoDiagnosis();
    }

    [Fact]
    public void RecordDiagnosis_WithoutItems_Throws()
    {
        Assert.Throws<ServiceOrderDiagnosisWithoutItemsException>(
            () => _serviceOrder.RecordDiagnosis("Nada encontrado.", [], []));
        AssertNoDiagnosis();
    }

    [Fact]
    public void RecordDiagnosis_WithTheSameServiceTwice_Throws()
    {
        Assert.Throws<DuplicateDiagnosedServiceException>(
            () => _serviceOrder.RecordDiagnosis(
                "Pneus.", [new DiagnosedService(_alignment, 1), new DiagnosedService(_alignment, 2)], []));
        AssertNoDiagnosis();
    }

    [Fact]
    public void RecordDiagnosis_WithTheSamePartTwice_Throws()
    {
        Assert.Throws<DuplicateDiagnosedPartException>(
            () => _serviceOrder.RecordDiagnosis(
                "Óleo.", [], [new DiagnosedPart(_oil, 1), new DiagnosedPart(_oil, 2)]));
        AssertNoDiagnosis();
    }

    [Fact]
    public void RecordDiagnosis_WithInactiveService_Throws()
    {
        _alignment.Deactivate();

        Assert.Throws<InactiveDiagnosedServiceException>(
            () => _serviceOrder.RecordDiagnosis("Pneus.", [new DiagnosedService(_alignment, 1)], []));
        AssertNoDiagnosis();
    }

    [Fact]
    public void RecordDiagnosis_WithInactivePart_Throws()
    {
        _oil.Deactivate();

        Assert.Throws<InactiveDiagnosedPartException>(
            () => _serviceOrder.RecordDiagnosis("Óleo.", [], [new DiagnosedPart(_oil, 1)]));
        AssertNoDiagnosis();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(short.MaxValue + 1)]
    public void RecordDiagnosis_WithInvalidServiceQuantity_Throws(int quantity)
    {
        Assert.Throws<InvalidDiagnosedServiceQuantityException>(
            () => _serviceOrder.RecordDiagnosis("Pneus.", [new DiagnosedService(_alignment, quantity)], []));
        AssertNoDiagnosis();
    }

    [Fact]
    public void RecordDiagnosis_WithTheMaximumServiceQuantity_IsAccepted()
    {
        _serviceOrder.RecordDiagnosis("Pneus.", [new DiagnosedService(_alignment, short.MaxValue)], []);

        Assert.Equal(short.MaxValue, Assert.Single(_serviceOrder.Services).Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.5)]
    public void RecordDiagnosis_WithPartQuantityNotAboveZero_Throws(decimal quantity)
    {
        Assert.Throws<InvalidDiagnosedPartQuantityException>(
            () => _serviceOrder.RecordDiagnosis("Óleo.", [], [new DiagnosedPart(_oil, quantity)]));
        AssertNoDiagnosis();
    }

    [Fact]
    public void RecordDiagnosis_WithPartQuantityAboveThreeDecimals_Throws()
    {
        Assert.Throws<InvalidQuantityPrecisionException>(
            () => _serviceOrder.RecordDiagnosis("Óleo.", [], [new DiagnosedPart(_oil, 1.2345m)]));
        AssertNoDiagnosis();
    }

    [Fact]
    public void RecordDiagnosis_WhenAnItemIsInvalid_KeepsThePreviousDiagnosis()
    {
        _serviceOrder.RecordDiagnosis("Primeira avaliação.", [new DiagnosedService(_alignment, 1)], []);
        _oil.Deactivate();

        Assert.Throws<InactiveDiagnosedPartException>(
            () => _serviceOrder.RecordDiagnosis(
                "Avaliação revisada.", [new DiagnosedService(_oilChange, 1)], [new DiagnosedPart(_oil, 1)]));

        Assert.Equal("Primeira avaliação.", _serviceOrder.Diagnosis);
        Assert.Equal(_alignment.Id, Assert.Single(_serviceOrder.Services).CatalogServiceId);
        Assert.Empty(_serviceOrder.Parts);
    }

    [Fact]
    public void RecordDiagnosis_WithNullItemLists_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _serviceOrder.RecordDiagnosis("Pneus.", null!, []));
        Assert.Throws<ArgumentNullException>(() => _serviceOrder.RecordDiagnosis("Pneus.", [], null!));
    }

    [Fact]
    public void Services_CannotBeChangedFromOutsideTheAggregate()
    {
        _serviceOrder.RecordDiagnosis("Pneus.", [new DiagnosedService(_alignment, 1)], []);

        var services = Assert.IsAssignableFrom<ICollection<ServiceOrderServiceItem>>(_serviceOrder.Services);
        Assert.True(services.IsReadOnly);
    }

    private void AssertNoDiagnosis()
    {
        Assert.Null(_serviceOrder.Diagnosis);
        Assert.Empty(_serviceOrder.Services);
        Assert.Empty(_serviceOrder.Parts);
    }

    // Status transitions belong to issue #19, so the tests set the status directly
    private void SetStatus(ServiceOrderStatusEnum status) =>
        typeof(ServiceOrder).GetProperty(nameof(ServiceOrder.Status))!.SetValue(_serviceOrder, status);
}
