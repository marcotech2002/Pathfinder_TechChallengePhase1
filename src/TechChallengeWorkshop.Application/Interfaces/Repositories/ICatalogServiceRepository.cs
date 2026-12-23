using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

public interface ICatalogServiceRepository
{
    void Add(CatalogService catalogService);

    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
