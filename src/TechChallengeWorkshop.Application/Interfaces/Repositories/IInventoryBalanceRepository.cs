using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

// Only stages changes: the handler commits them through IUnitOfWork.
// An item without an inventory record has no balance here
public interface IInventoryBalanceRepository
{
    void Add(InventoryBalance inventoryBalance);

    // Read-only: the returned balance is not tracked, so changes to it are not saved
    Task<InventoryBalance?> GetByPartConsumableIdAsync(
        Guid partConsumableId,
        CancellationToken cancellationToken = default);

    // Tracked: use it when the balance will be changed and committed
    Task<InventoryBalance?> GetByPartConsumableIdForUpdateAsync(
        Guid partConsumableId,
        CancellationToken cancellationToken = default);

    // Read-only
    Task<IReadOnlyList<InventoryBalance>> GetAllAsync(CancellationToken cancellationToken = default);
}
