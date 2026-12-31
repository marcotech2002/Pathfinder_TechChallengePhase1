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

    // Split query: one query per collection, instead of one join that repeats every service for every part
    public Task<ServiceOrder?> GetByIdWithDiagnosisAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.ServiceOrders
            .AsNoTracking()
            .Include(serviceOrder => serviceOrder.Services)
            .Include(serviceOrder => serviceOrder.Parts)
            .AsSplitQuery()
            .SingleOrDefaultAsync(serviceOrder => serviceOrder.Id == id, cancellationToken);

    // The lock is taken on the order row only; the items are loaded afterwards, already under that lock
    public async Task<ServiceOrder?> GetByIdWithDiagnosisForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var serviceOrders = await context.ServiceOrders
            .FromSql($"SELECT * FROM service_orders WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken);
        var serviceOrder = serviceOrders.SingleOrDefault();

        if (serviceOrder is not null)
        {
            await context.Entry(serviceOrder).Collection(order => order.Services).LoadAsync(cancellationToken);
            await context.Entry(serviceOrder).Collection(order => order.Parts).LoadAsync(cancellationToken);
        }

        return serviceOrder;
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
