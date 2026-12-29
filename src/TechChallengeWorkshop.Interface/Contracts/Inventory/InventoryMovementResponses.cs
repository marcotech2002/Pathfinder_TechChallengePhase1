using TechChallengeWorkshop.Application.Features.InventoryMovements;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.Inventory;

public sealed record InventoryMovementResponse(
    Guid Id,
    Guid PartConsumableId,
    InventoryMovementTypeEnum Type,
    decimal Quantity,
    DateTime OccurredAt,
    Guid ResponsibleId,
    string Reason)
{
    public static InventoryMovementResponse FromResult(InventoryMovementResult result) => new(
        result.Id,
        result.PartConsumableId,
        result.Type,
        result.Quantity,
        result.OccurredAt,
        result.ResponsibleId,
        result.Reason);
}

// The new movement and the balance it produced
public sealed record RecordedMovementResponse(InventoryMovementResponse Movement, InventoryBalanceResponse Balance)
{
    public static RecordedMovementResponse FromResult(RecordedMovementResult result) => new(
        InventoryMovementResponse.FromResult(result.Movement),
        InventoryBalanceResponse.FromResult(result.Balance));
}
