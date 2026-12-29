using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.InventoryMovements;

public sealed record InventoryMovementResult(
    Guid Id,
    Guid PartConsumableId,
    InventoryMovementTypeEnum Type,
    decimal Quantity,
    DateTime OccurredAt,
    Guid ResponsibleId,
    string Reason)
{
    public static InventoryMovementResult FromEntity(InventoryMovement movement) => new(
        movement.Id,
        movement.PartConsumableId,
        movement.Type,
        movement.Quantity.Value,
        movement.OccurredAt,
        movement.ResponsibleId,
        movement.Reason);
}
