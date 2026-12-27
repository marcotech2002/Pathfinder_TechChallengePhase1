using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

public interface ICatalogServiceRepository
{
    void Add(CatalogService catalogService);

    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default);

    // Read-only: the returned service is not tracked, so changes to it are not saved
    Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Read-only listing, ordered by name
    Task<IReadOnlyList<CatalogService>> GetAllAsync(CancellationToken cancellationToken = default);
}
