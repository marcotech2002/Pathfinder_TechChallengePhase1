using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class InventoryBalanceRepository(AppDbContext context) : IInventoryBalanceRepository
{
    public void Add(InventoryBalance inventoryBalance) => context.InventoryBalances.Add(inventoryBalance);

    public Task<InventoryBalance?> GetByPartConsumableIdAsync(
        Guid partConsumableId,
        CancellationToken cancellationToken = default) =>
        context.InventoryBalances
            .AsNoTracking()
            .SingleOrDefaultAsync(balance => balance.PartConsumableId == partConsumableId, cancellationToken);

    public Task<InventoryBalance?> GetByPartConsumableIdForUpdateAsync(
        Guid partConsumableId,
        CancellationToken cancellationToken = default) =>
        context.InventoryBalances
            .SingleOrDefaultAsync(balance => balance.PartConsumableId == partConsumableId, cancellationToken);

    public async Task<IReadOnlyList<InventoryBalance>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.InventoryBalances
            .AsNoTracking()
            .ToListAsync(cancellationToken);
}
