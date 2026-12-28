using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class CatalogServiceRepository(AppDbContext context) : ICatalogServiceRepository
{
    public void Add(CatalogService catalogService) => context.CatalogServices.Add(catalogService);

    public Task<bool> ExistsByNameAsync(
        string name,
        Guid? exceptId = null,
        CancellationToken cancellationToken = default) =>
        context.CatalogServices.AnyAsync(
            s => s.Name == name && (exceptId == null || s.Id != exceptId),
            cancellationToken);

    public Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.CatalogServices.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<CatalogService?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.CatalogServices.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<CatalogService>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.CatalogServices
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
}
