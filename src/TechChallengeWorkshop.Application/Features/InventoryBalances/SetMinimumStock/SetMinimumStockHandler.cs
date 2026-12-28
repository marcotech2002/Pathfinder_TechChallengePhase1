using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.InventoryBalances.SetMinimumStock;

public sealed class SetMinimumStockHandler(
    IPartConsumableRepository partConsumableRepository,
    IInventoryBalanceRepository inventoryBalanceRepository,
    IUnitOfWork unitOfWork)
{
    // Returns null when the part or consumable does not exist
    public async Task<InventoryBalanceResult?> HandleAsync(
        SetMinimumStockCommand command,
        CancellationToken cancellationToken = default)
    {
        var minimumStock = new Quantity(command.MinimumStock);

        var partConsumable = await partConsumableRepository.GetByIdAsync(command.PartConsumableId, cancellationToken);
        if (partConsumable is null)
            return null;

        var balance = await inventoryBalanceRepository.GetByPartConsumableIdForUpdateAsync(
            command.PartConsumableId,
            cancellationToken);
        if (balance is null)
        {
            // The first minimum stock of an item creates its inventory record
            balance = InventoryBalance.Empty(command.PartConsumableId);
            inventoryBalanceRepository.Add(balance);
        }

        balance.SetMinimumStock(minimumStock);
        await unitOfWork.CommitAsync(cancellationToken);

        return InventoryBalanceResult.FromEntities(partConsumable, balance);
    }
}
