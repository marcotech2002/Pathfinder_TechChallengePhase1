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

    // Read-only: the returned service is not tracked, so changes to it are not saved
    Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Tracked: use it when the service will be changed and saved with IUnitOfWork.CommitAsync
    Task<CatalogService?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    // Read-only listing, ordered by name
    Task<IReadOnlyList<CatalogService>> GetAllAsync(CancellationToken cancellationToken = default);
}
