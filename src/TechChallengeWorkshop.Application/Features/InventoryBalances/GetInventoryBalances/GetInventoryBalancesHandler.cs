using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.InventoryBalances.GetInventoryBalances;

public sealed class GetInventoryBalancesHandler(
    IPartConsumableRepository partConsumableRepository,
    IInventoryBalanceRepository inventoryBalanceRepository)
{
    public async Task<IReadOnlyList<InventoryBalanceResult>> HandleAsync(
        GetInventoryBalancesQuery query,
        CancellationToken cancellationToken = default)
    {
        // Balances first: an item created between the two reads is listed with zeros instead of being lost.
        // The reads are sequential because both repositories share the same DbContext
        var balances = (await inventoryBalanceRepository.GetAllAsync(cancellationToken))
            .ToDictionary(balance => balance.PartConsumableId);
        var partsConsumables = await partConsumableRepository.GetAllAsync(cancellationToken);

        return partsConsumables
            .Select(item => InventoryBalanceResult.FromEntities(item, balances.GetValueOrDefault(item.Id)))
            .ToArray();
    }
}
