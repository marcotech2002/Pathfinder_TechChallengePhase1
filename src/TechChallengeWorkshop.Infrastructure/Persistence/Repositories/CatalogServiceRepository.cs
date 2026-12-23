using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class CatalogServiceRepository(AppDbContext context) : ICatalogServiceRepository
{
    public void Add(CatalogService catalogService) => context.CatalogServices.Add(catalogService);

    public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default) =>
        context.CatalogServices.AnyAsync(s => s.Name == name, cancellationToken);

    public Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.CatalogServices.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
}
