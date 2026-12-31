using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class ServiceOrderRepository(AppDbContext context) : IServiceOrderRepository
{
    public Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.ServiceOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(serviceOrder => serviceOrder.Id == id, cancellationToken);

    public async Task<ServiceOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var serviceOrders = await context.ServiceOrders
            .FromSql($"SELECT * FROM service_orders WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return serviceOrders.SingleOrDefault();
    }

    public async Task<IReadOnlyList<ServiceOrder>> GetByVehicleIdAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default) =>
        await context.ServiceOrders
            .AsNoTracking()
            .Where(serviceOrder => serviceOrder.VehicleId == vehicleId)
            .ToListAsync(cancellationToken);

    public void Add(ServiceOrder serviceOrder) => context.ServiceOrders.Add(serviceOrder);
}
