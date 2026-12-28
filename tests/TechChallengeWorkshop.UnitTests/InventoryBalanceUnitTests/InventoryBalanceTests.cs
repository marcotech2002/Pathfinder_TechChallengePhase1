using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.InventoryBalanceUnitTests;

public class InventoryBalanceTests
{
    [Fact]
    public void Constructor_WithValidData_CalculatesTheAvailableQuantity()
    {
        var partConsumableId = Guid.NewGuid();

        var balance = new InventoryBalance(partConsumableId, new(10.5m), new(4.125m), new(2m));

        Assert.NotEqual(Guid.Empty, balance.Id);
        Assert.Equal(partConsumableId, balance.PartConsumableId);
        Assert.Equal(new Quantity(10.5m), balance.PhysicalQuantity);
        Assert.Equal(new Quantity(4.125m), balance.ReservedQuantity);
        Assert.Equal(new Quantity(6.375m), balance.AvailableQuantity);
        Assert.Equal(new Quantity(2m), balance.MinimumStock);
    }

    [Fact]
    public void Constructor_WithReservedEqualToPhysical_LeavesNothingAvailable() =>
        Assert.Equal(Quantity.Zero, NewBalance(physical: 5m, reserved: 5m).AvailableQuantity);

    [Fact]
    public void Constructor_WithReservedAbovePhysical_ThrowsReservedQuantityExceedsPhysicalException() =>
        Assert.Throws<ReservedQuantityExceedsPhysicalException>(
            () => NewBalance(physical: 5m, reserved: 5.001m));

    [Fact]
    public void Constructor_WithoutPartConsumable_ThrowsInventoryPartConsumableNotIdentifiedException() =>
        Assert.Throws<InventoryPartConsumableNotIdentifiedException>(
            () => InventoryBalance.Empty(Guid.Empty));

    [Fact]
    public void Constructor_WithoutAQuantity_ThrowsArgumentNullException()
    {
        var id = Guid.NewGuid();

        Assert.Throws<ArgumentNullException>(
            () => new InventoryBalance(id, null!, Quantity.Zero, Quantity.Zero));
        Assert.Throws<ArgumentNullException>(
            () => new InventoryBalance(id, Quantity.Zero, null!, Quantity.Zero));
        Assert.Throws<ArgumentNullException>(
            () => new InventoryBalance(id, Quantity.Zero, Quantity.Zero, null!));
    }

    [Theory]
    [InlineData(10, 4, 7, true)]
    [InlineData(10, 4, 6, false)]
    [InlineData(10, 4, 5, false)]
    [InlineData(0, 0, 0, false)]
    [InlineData(0, 0, 1, true)]
    public void IsBelowMinimum_ComparesTheAvailableQuantityWithTheMinimum(
        int physical,
        int reserved,
        int minimum,
        bool expected) =>
        Assert.Equal(expected, NewBalance(physical, reserved, minimum).IsBelowMinimum);

    [Fact]
    public void Empty_HasEveryQuantityAtZeroAndNoAlert()
    {
        var balance = InventoryBalance.Empty(Guid.NewGuid());

        Assert.Equal(Quantity.Zero, balance.PhysicalQuantity);
        Assert.Equal(Quantity.Zero, balance.ReservedQuantity);
        Assert.Equal(Quantity.Zero, balance.AvailableQuantity);
        Assert.Equal(Quantity.Zero, balance.MinimumStock);
        Assert.False(balance.IsBelowMinimum);
    }

    [Fact]
    public void SetMinimumStock_UpdatesTheAlertAndKeepsTheBalances()
    {
        var balance = NewBalance(physical: 10m, reserved: 4m);

        balance.SetMinimumStock(new Quantity(6.001m));

        Assert.Equal(new Quantity(6.001m), balance.MinimumStock);
        Assert.True(balance.IsBelowMinimum);
        Assert.Equal(new Quantity(10m), balance.PhysicalQuantity);
        Assert.Equal(new Quantity(4m), balance.ReservedQuantity);
        Assert.Equal(new Quantity(6m), balance.AvailableQuantity);
    }

    [Fact]
    public void SetMinimumStock_WithoutValue_ThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => NewBalance().SetMinimumStock(null!));

    private static InventoryBalance NewBalance(decimal physical = 0m, decimal reserved = 0m, decimal minimum = 0m) =>
        new(Guid.NewGuid(), new Quantity(physical), new Quantity(reserved), new Quantity(minimum));
}
