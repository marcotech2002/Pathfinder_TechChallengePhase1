using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

// The history is permanent, so there is no update or delete.
// Only stages changes: the handler commits them through IUnitOfWork, together with the balance
public interface IInventoryMovementRepository
{
    void Add(InventoryMovement inventoryMovement);

    // Read-only, newest first
    Task<IReadOnlyList<InventoryMovement>> GetByPartConsumableIdAsync(
        Guid partConsumableId,
        CancellationToken cancellationToken = default);
}
