using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.InventoryMovementUnitTests;

// Every case starts with 10 physical, 4 reserved and 6 available
public class InventoryBalanceOperationsTests
{
    private const string Reason = "NF 1234";
    private static readonly Guid Responsible = Guid.NewGuid();

    private readonly InventoryBalance _balance =
        new(Guid.NewGuid(), new Quantity(10m), new Quantity(4m), new Quantity(2m));

    [Fact]
    public void RegisterEntry_IncreasesPhysicalAndAvailable()
    {
        var before = DateTime.UtcNow.AddMilliseconds(-1);

        var movement = _balance.RegisterEntry(new Quantity(5.125m), "  NF 1234 ", Responsible);

        AssertBalance(15.125m, 4m, 11.125m);
        Assert.NotEqual(Guid.Empty, movement.Id);
        Assert.Equal(_balance.PartConsumableId, movement.PartConsumableId);
        Assert.Equal(Responsible, movement.ResponsibleId);
        Assert.Equal(InventoryMovementTypeEnum.Entry, movement.Type);
        Assert.Equal(new Quantity(5.125m), movement.Quantity);
        Assert.Equal("NF 1234", movement.Reason);
        Assert.Equal(DateTimeKind.Utc, movement.OccurredAt.Kind);
        Assert.InRange(movement.OccurredAt, before, DateTime.UtcNow);
    }

    [Fact]
    public void RegisterEntry_AboveTheMaximum_ThrowsAndChangesNothing()
    {
        Assert.Throws<QuantityCeilingException>(
            () => _balance.RegisterEntry(new Quantity(Quantity.MaxValue), Reason, Responsible));

        AssertBalance(10m, 4m, 6m);
    }

    [Fact]
    public void RegisterExit_OfEverythingAvailable_KeepsTheReservedQuantity()
    {
        var movement = _balance.RegisterExit(new Quantity(6m), Reason, Responsible);

        AssertBalance(4m, 4m, 0m);
        Assert.Equal(InventoryMovementTypeEnum.Exit, movement.Type);
        Assert.Equal(new Quantity(6m), movement.Quantity);
    }

    [Theory]
    [InlineData("6.001")]
    [InlineData("10")]
    [InlineData("10.001")]
    public void RegisterExit_AboveTheAvailable_ThrowsAndChangesNothing(string quantity)
    {
        var exception = Assert.Throws<InsufficientStockException>(
            () => _balance.RegisterExit(Parse(quantity), Reason, Responsible));

        Assert.Contains($"solicitado {quantity}, disponível 6", exception.Message);
        AssertBalance(10m, 4m, 6m);
    }

    [Theory]
    [InlineData("3", "0", "7", "4", "3")]
    [InlineData("6", "0", "4", "4", "0")]
    [InlineData("3", "3", "7", "1", "6")]
    [InlineData("8", "4", "2", "0", "2")]
    [InlineData("10", "4", "0", "0", "0")]
    [InlineData("2.5", "0.125", "7.5", "3.875", "3.625")]
    public void WriteOff_ReducesPhysicalAndOnlyTheInformedReservedQuantity(
        string quantity, string reserved, string physicalAfter, string reservedAfter, string availableAfter)
    {
        var movement = _balance.WriteOff(Parse(quantity), Parse(reserved), Reason, Responsible);

        AssertBalance(Parse(physicalAfter).Value, Parse(reservedAfter).Value, Parse(availableAfter).Value);
        Assert.Equal(InventoryMovementTypeEnum.Exit, movement.Type);
        Assert.Equal(Parse(quantity), movement.Quantity);
    }

    [Theory]
    [InlineData("3", "3.001", typeof(ReservedQuantityExceedsWriteOffException))]
    [InlineData("5", "4.001", typeof(InsufficientReservedQuantityException))]
    [InlineData("6.001", "0", typeof(InsufficientStockException))]
    [InlineData("10", "3.999", typeof(InsufficientStockException))]
    [InlineData("10.001", "4", typeof(InsufficientStockException))]
    public void WriteOff_WithInvalidQuantities_ThrowsAndChangesNothing(
        string quantity, string reserved, Type expected)
    {
        Assert.Throws(expected, () => _balance.WriteOff(Parse(quantity), Parse(reserved), Reason, Responsible));

        AssertBalance(10m, 4m, 6m);
    }

    public static TheoryData<string, Func<InventoryBalance, Quantity, string, Guid, InventoryMovement>> Operations() => new()
    {
        { "entry", (balance, quantity, reason, responsible) => balance.RegisterEntry(quantity, reason, responsible) },
        { "exit", (balance, quantity, reason, responsible) => balance.RegisterExit(quantity, reason, responsible) },
        { "write-off", (balance, quantity, reason, responsible) =>
            balance.WriteOff(quantity, Quantity.Zero, reason, responsible) }
    };

    [Theory]
    [MemberData(nameof(Operations))]
    public void EveryOperation_WithInvalidData_ThrowsAndChangesNothing(
        string name, Func<InventoryBalance, Quantity, string, Guid, InventoryMovement> operation)
    {
        Assert.NotEmpty(name);
        var one = new Quantity(1m);

        Assert.Throws<InvalidMovementQuantityException>(() => operation(_balance, Quantity.Zero, Reason, Responsible));
        Assert.Throws<ArgumentNullException>(() => operation(_balance, null!, Reason, Responsible));
        Assert.Throws<EmptyMovementReasonException>(() => operation(_balance, one, null!, Responsible));
        Assert.Throws<EmptyMovementReasonException>(() => operation(_balance, one, "  ", Responsible));
        Assert.Throws<MovementReasonTooLongException>(
            () => operation(_balance, one, new string('m', InventoryMovement.ReasonMaxLength + 1), Responsible));
        Assert.Throws<MovementResponsibleNotIdentifiedException>(() => operation(_balance, one, Reason, Guid.Empty));

        AssertBalance(10m, 4m, 6m);
    }

    [Fact]
    public void Operations_KeepTheMinimumStockAndUpdateTheAlert()
    {
        _balance.RegisterExit(new Quantity(4.001m), Reason, Responsible);
        Assert.True(_balance.IsBelowMinimum);

        _balance.RegisterEntry(new Quantity(0.001m), Reason, Responsible);
        Assert.False(_balance.IsBelowMinimum);
        Assert.Equal(new Quantity(2m), _balance.MinimumStock);
    }

    private static Quantity Parse(string value) =>
        new(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture));

    private void AssertBalance(decimal physical, decimal reserved, decimal available)
    {
        Assert.Equal(new Quantity(physical), _balance.PhysicalQuantity);
        Assert.Equal(new Quantity(reserved), _balance.ReservedQuantity);
        Assert.Equal(new Quantity(available), _balance.AvailableQuantity);
    }
}
