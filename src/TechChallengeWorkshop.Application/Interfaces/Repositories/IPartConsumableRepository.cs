using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

// Only stages changes: the handler commits them through IUnitOfWork
public interface IPartConsumableRepository
{
    void Add(PartConsumable partConsumable);

    // Expects a code already normalized by PartConsumable.NormalizeCode.
    // exceptId lets an update keep its own code without a false conflict
    Task<bool> ExistsByCodeAsync(
        string code,
        Guid? exceptId = null,
        CancellationToken cancellationToken = default);

    // Read-only: the returned item is not tracked, so changes to it are not saved
    Task<PartConsumable?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Read-only, active or inactive, in a single query. Unknown ids are simply left out
    Task<IReadOnlyList<PartConsumable>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    // Tracked: use it when the item will be changed and committed
    Task<PartConsumable?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    // Read-only listing with active and inactive items, ordered by name
    Task<IReadOnlyList<PartConsumable>> GetAllAsync(CancellationToken cancellationToken = default);
}
