using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class PartConsumableRepository(AppDbContext context) : IPartConsumableRepository
{
    public void Add(PartConsumable partConsumable) => context.PartsConsumables.Add(partConsumable);

    public Task<bool> ExistsByCodeAsync(
        string code,
        Guid? exceptId = null,
        CancellationToken cancellationToken = default) =>
        context.PartsConsumables.AnyAsync(
            partConsumable => partConsumable.Code == code
                && (exceptId == null || partConsumable.Id != exceptId),
            cancellationToken);

    public Task<PartConsumable?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.PartsConsumables
            .AsNoTracking()
            .SingleOrDefaultAsync(partConsumable => partConsumable.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PartConsumable>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default) =>
        ids.Count == 0
            ? []
            : await context.PartsConsumables
                .AsNoTracking()
                .Where(partConsumable => ids.Contains(partConsumable.Id))
                .ToListAsync(cancellationToken);

    public Task<PartConsumable?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.PartsConsumables
            .SingleOrDefaultAsync(partConsumable => partConsumable.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PartConsumable>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.PartsConsumables
            .AsNoTracking()
            .OrderBy(partConsumable => partConsumable.Name)
            .ThenBy(partConsumable => partConsumable.Code)
            .ToListAsync(cancellationToken);
}
