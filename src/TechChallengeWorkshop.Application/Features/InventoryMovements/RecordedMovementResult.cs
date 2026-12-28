using TechChallengeWorkshop.Application.Features.InventoryBalances;

namespace TechChallengeWorkshop.Application.Features.InventoryMovements;

// The new movement and the balance it produced
public sealed record RecordedMovementResult(InventoryMovementResult Movement, InventoryBalanceResult Balance);
