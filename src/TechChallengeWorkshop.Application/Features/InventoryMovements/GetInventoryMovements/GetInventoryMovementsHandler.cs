using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.InventoryMovements.GetInventoryMovements;

public sealed class GetInventoryMovementsHandler(
    IPartConsumableRepository partConsumableRepository,
    IInventoryMovementRepository inventoryMovementRepository)
{
    // Returns null when the part or consumable does not exist, and an empty list when it has no movements
    public async Task<IReadOnlyList<InventoryMovementResult>?> HandleAsync(
        GetInventoryMovementsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (await partConsumableRepository.GetByIdAsync(query.PartConsumableId, cancellationToken) is null)
            return null;

        var movements = await inventoryMovementRepository.GetByPartConsumableIdAsync(
            query.PartConsumableId,
            cancellationToken);

        return movements.Select(InventoryMovementResult.FromEntity).ToArray();
    }
}
