using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities;

// Table "movimentacao_estoque" in the ERD. The history is permanent: nothing changes a recorded movement
public sealed class InventoryMovement : Entity
{
    public const int ReasonMaxLength = 255;

    public Guid PartConsumableId { get; private set; }
    public Guid ResponsibleId { get; private set; }
    public InventoryMovementTypeEnum Type { get; private set; }
    public Quantity Quantity { get; private set; } = null!;
    public DateTime OccurredAt { get; private set; }

    // Also the reference of the movement, such as an invoice number
    public string Reason { get; private set; } = null!;

    private InventoryMovement()
    {
    }

    // Internal: only InventoryBalance records movements, so the balance always changes with the history
    internal InventoryMovement(
        Guid partConsumableId,
        Guid responsibleId,
        InventoryMovementTypeEnum type,
        Quantity quantity,
        string reason)
    {
        ArgumentNullException.ThrowIfNull(quantity);

        if (partConsumableId == Guid.Empty)
            throw new InventoryPartConsumableNotIdentifiedException();
        if (responsibleId == Guid.Empty)
            throw new MovementResponsibleNotIdentifiedException();
        if (quantity == Quantity.Zero)
            throw new InvalidMovementQuantityException();

        var trimmedReason = reason?.Trim();
        if (string.IsNullOrEmpty(trimmedReason))
            throw new EmptyMovementReasonException();
        if (trimmedReason.Length > ReasonMaxLength)
            throw new MovementReasonTooLongException(ReasonMaxLength);

        PartConsumableId = partConsumableId;
        ResponsibleId = responsibleId;
        Type = type;
        Quantity = quantity;
        Reason = trimmedReason;

        // The database keeps microseconds, so the value is the same before and after being saved
        var now = DateTime.UtcNow;
        OccurredAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
