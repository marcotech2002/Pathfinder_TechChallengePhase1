namespace TechChallengeWorkshop.Application.Features.InventoryMovements.WriteOffInventory;

public sealed record WriteOffInventoryCommand(
    Guid PartConsumableId,
    decimal Quantity,
    decimal ReservedQuantity,
    string Reason,
    Guid ResponsibleId);
