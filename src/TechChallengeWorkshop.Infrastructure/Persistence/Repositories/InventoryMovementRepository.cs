using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class InventoryMovementRepository(AppDbContext context) : IInventoryMovementRepository
{
    public void Add(InventoryMovement inventoryMovement) => context.InventoryMovements.Add(inventoryMovement);

    public async Task<IReadOnlyList<InventoryMovement>> GetByPartConsumableIdAsync(
        Guid partConsumableId,
        CancellationToken cancellationToken = default) =>
        await context.InventoryMovements
            .AsNoTracking()
            .Where(movement => movement.PartConsumableId == partConsumableId)
            .OrderByDescending(movement => movement.OccurredAt)
            .ThenBy(movement => movement.Id)
            .ToListAsync(cancellationToken);
}
