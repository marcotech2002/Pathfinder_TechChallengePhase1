using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;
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

        SetQuantities(physicalQuantity, reservedQuantity);
        PartConsumableId = partConsumableId;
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

    // Each operation returns the movement to be saved with the balance. When one is refused, nothing changes
    public InventoryMovement RegisterEntry(Quantity quantity, string reason, Guid responsibleId)
    {
        var movement = NewMovement(InventoryMovementTypeEnum.Entry, quantity, reason, responsibleId);

        SetQuantities(new Quantity(PhysicalQuantity.Value + quantity.Value), ReservedQuantity);
        return movement;
    }

    // A general withdrawal: it only takes what is available, never the reserved quantity
    public InventoryMovement RegisterExit(Quantity quantity, string reason, Guid responsibleId)
    {
        var movement = NewMovement(InventoryMovementTypeEnum.Exit, quantity, reason, responsibleId);
        EnsureAvailable(quantity.Value);

        SetQuantities(new Quantity(PhysicalQuantity.Value - quantity.Value), ReservedQuantity);
        return movement;
    }

    // Consumption of an item. reservedQuantity is the part of it that had been reserved; the caller must
    // state it, because taking it automatically could use the reservation of someone else
    public InventoryMovement WriteOff(
        Quantity quantity,
        Quantity reservedQuantity,
        string reason,
        Guid responsibleId)
    {
        ArgumentNullException.ThrowIfNull(reservedQuantity);

        // The ERD has no type of its own for a write-off
        var movement = NewMovement(InventoryMovementTypeEnum.Exit, quantity, reason, responsibleId);
        if (reservedQuantity.Value > quantity.Value)
            throw new ReservedQuantityExceedsWriteOffException();
        if (reservedQuantity.Value > ReservedQuantity.Value)
            throw new InsufficientReservedQuantityException(reservedQuantity.Value, ReservedQuantity.Value);
        EnsureAvailable(quantity.Value - reservedQuantity.Value);

        SetQuantities(
            new Quantity(PhysicalQuantity.Value - quantity.Value),
            new Quantity(ReservedQuantity.Value - reservedQuantity.Value));
        return movement;
    }

    private InventoryMovement NewMovement(
        InventoryMovementTypeEnum type,
        Quantity quantity,
        string reason,
        Guid responsibleId) =>
        new(PartConsumableId, responsibleId, type, quantity, reason);

    private void EnsureAvailable(decimal requested)
    {
        if (requested > AvailableQuantity.Value)
            throw new InsufficientStockException(requested, AvailableQuantity.Value);
    }

    // The only place that changes the quantities, so the three of them always match
    private void SetQuantities(Quantity physicalQuantity, Quantity reservedQuantity)
    {
        if (reservedQuantity.Value > physicalQuantity.Value)
            throw new ReservedQuantityExceedsPhysicalException();

        PhysicalQuantity = physicalQuantity;
        ReservedQuantity = reservedQuantity;
        AvailableQuantity = new Quantity(physicalQuantity.Value - reservedQuantity.Value);
    }
}
