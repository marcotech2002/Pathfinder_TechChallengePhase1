using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.InventoryBalances.GetInventoryBalanceByPartConsumableId;

public sealed class GetInventoryBalanceByPartConsumableIdHandler(
    IPartConsumableRepository partConsumableRepository,
    IInventoryBalanceRepository inventoryBalanceRepository)
{
    // Returns null only when the part or consumable does not exist
    public async Task<InventoryBalanceResult?> HandleAsync(
        GetInventoryBalanceByPartConsumableIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var partConsumable = await partConsumableRepository.GetByIdAsync(query.PartConsumableId, cancellationToken);
        if (partConsumable is null)
            return null;

        var balance = await inventoryBalanceRepository.GetByPartConsumableIdAsync(
            query.PartConsumableId,
            cancellationToken);

        return InventoryBalanceResult.FromEntities(partConsumable, balance);
    }
}
