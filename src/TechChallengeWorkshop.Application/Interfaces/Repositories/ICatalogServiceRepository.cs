using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

public interface ICatalogServiceRepository
{
    void Add(CatalogService catalogService);

    // exceptId: ignores that service, so an update can keep its own name
    Task<bool> ExistsByNameAsync(
        string name,
        Guid? exceptId = null,
        CancellationToken cancellationToken = default);

    // Read-only, active or removed: lets a new service with a removed service's name point to its reactivation
    Task<CatalogService?> GetByNameAsync(string name, CancellationToken cancellationToken = default);

    // Read-only: the returned service is not tracked, so changes to it are not saved
    Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Read-only, active or removed, in a single query. Unknown ids are simply left out
    Task<IReadOnlyList<CatalogService>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    // Tracked: use it when the service will be changed and saved with IUnitOfWork.CommitAsync
    Task<CatalogService?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    // Read-only listing of the active services, ordered by name: removed services are left out
    Task<IReadOnlyList<CatalogService>> GetAllActiveAsync(CancellationToken cancellationToken = default);
}
