using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.InventoryMovements.RegisterInventoryMovement;

public sealed record RegisterInventoryMovementCommand(
    Guid PartConsumableId,
    InventoryMovementTypeEnum Type,
    decimal Quantity,
    string Reason,
    Guid ResponsibleId);
