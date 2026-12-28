namespace TechChallengeWorkshop.Application.Features.InventoryBalances.SetMinimumStock;

public sealed record SetMinimumStockCommand(Guid PartConsumableId, decimal MinimumStock);
