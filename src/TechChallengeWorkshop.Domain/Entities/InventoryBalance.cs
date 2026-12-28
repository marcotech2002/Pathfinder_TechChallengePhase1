using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities;

// Table "estoque" in the ERD: at most one balance per part or consumable
public sealed class InventoryBalance : Entity
{
    public Guid PartConsumableId { get; private set; }
    public Quantity PhysicalQuantity { get; private set; } = null!;
    public Quantity ReservedQuantity { get; private set; } = null!;

    // Generated column in the database. It is also set here so that a balance not saved yet has the same value
    public Quantity AvailableQuantity { get; private set; } = null!;
    public Quantity MinimumStock { get; private set; } = null!;

    // An available quantity equal to the minimum does not raise the alert
    public bool IsBelowMinimum => AvailableQuantity.Value < MinimumStock.Value;

    private InventoryBalance()
    {
    }

    public InventoryBalance(
        Guid partConsumableId,
        Quantity physicalQuantity,
        Quantity reservedQuantity,
        Quantity minimumStock)
    {
        ArgumentNullException.ThrowIfNull(physicalQuantity);
        ArgumentNullException.ThrowIfNull(reservedQuantity);
        ArgumentNullException.ThrowIfNull(minimumStock);

        if (partConsumableId == Guid.Empty)
            throw new InventoryPartConsumableNotIdentifiedException();
        if (reservedQuantity.Value > physicalQuantity.Value)
            throw new ReservedQuantityExceedsPhysicalException();

        PartConsumableId = partConsumableId;
        PhysicalQuantity = physicalQuantity;
        ReservedQuantity = reservedQuantity;
        AvailableQuantity = new Quantity(physicalQuantity.Value - reservedQuantity.Value);
        MinimumStock = minimumStock;
    }

    // Balance of an item that has no inventory record yet
    public static InventoryBalance Empty(Guid partConsumableId) =>
        new(partConsumableId, Quantity.Zero, Quantity.Zero, Quantity.Zero);

    public void SetMinimumStock(Quantity minimumStock)
    {
        ArgumentNullException.ThrowIfNull(minimumStock);

        MinimumStock = minimumStock;
    }
}
