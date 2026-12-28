using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.InventoryBalances;

public sealed record InventoryBalanceResult(
    Guid PartConsumableId,
    string Code,
    string Name,
    PartConsumableTypeEnum Type,
    bool IsActive,
    decimal PhysicalQuantity,
    decimal ReservedQuantity,
    decimal AvailableQuantity,
    decimal MinimumStock,
    bool IsBelowMinimum)
{
    // An item without an inventory record is reported with every quantity at zero
    public static InventoryBalanceResult FromEntities(PartConsumable partConsumable, InventoryBalance? balance)
    {
        balance ??= InventoryBalance.Empty(partConsumable.Id);

        return new(
            partConsumable.Id,
            partConsumable.Code,
            partConsumable.Name,
            partConsumable.Type,
            partConsumable.IsActive,
            balance.PhysicalQuantity.Value,
            balance.ReservedQuantity.Value,
            balance.AvailableQuantity.Value,
            balance.MinimumStock.Value,
            balance.IsBelowMinimum);
    }
}
