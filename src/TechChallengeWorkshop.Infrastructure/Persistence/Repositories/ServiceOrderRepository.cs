using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Features.Tracking;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class ServiceOrderRepository(AppDbContext context) : IServiceOrderRepository
{
    public Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.ServiceOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(serviceOrder => serviceOrder.Id == id, cancellationToken);

    // A single round trip: the unique index on tracking_token_hash finds the order, the join brings
    // the vehicle by its primary key, and only the five columns of the response leave the database
    public Task<TrackingResult?> GetTrackingByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        context.ServiceOrders
            .AsNoTracking()
            .Where(serviceOrder => serviceOrder.TrackingTokenHash == tokenHash)
            .Join(
                context.Vehicles,
                serviceOrder => serviceOrder.VehicleId,
                vehicle => vehicle.Id,
                (serviceOrder, vehicle) => new TrackingResult(
                    serviceOrder.Id,
                    serviceOrder.Status,
                    serviceOrder.OpenedAt,
                    vehicle.Brand,
                    vehicle.Model))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<ServiceOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.ServiceOrders.SingleOrDefaultAsync(serviceOrder => serviceOrder.Id == id, cancellationToken);

    public Task<bool> ExistsByVehicleIdAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
        context.ServiceOrders.AnyAsync(serviceOrder => serviceOrder.VehicleId == vehicleId, cancellationToken);

    // Must stay in step with ServiceOrder.IsOpen, which EF cannot translate to SQL
    public Task<bool> HasOpenServiceOrderAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
        context.ServiceOrders.AnyAsync(
            serviceOrder => serviceOrder.VehicleId == vehicleId
                && serviceOrder.Status != ServiceOrderStatusEnum.Delivered,
            cancellationToken);

    public void Add(ServiceOrder serviceOrder) => context.ServiceOrders.Add(serviceOrder);
}
