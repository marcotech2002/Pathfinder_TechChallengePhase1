using TechChallengeWorkshop.Application.Features.InventoryBalances;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.Inventory;

public sealed record InventoryBalanceResponse(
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
    public static InventoryBalanceResponse FromResult(InventoryBalanceResult result) => new(
        result.PartConsumableId,
        result.Code,
        result.Name,
        result.Type,
        result.IsActive,
        result.PhysicalQuantity,
        result.ReservedQuantity,
        result.AvailableQuantity,
        result.MinimumStock,
        result.IsBelowMinimum);
}
