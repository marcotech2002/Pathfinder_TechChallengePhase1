using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

public interface ICatalogServiceRepository
{
    void Add(CatalogService catalogService);

    Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
