using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class ServiceOrderRepository(AppDbContext context) : IServiceOrderRepository
{
    public Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.ServiceOrders.SingleOrDefaultAsync(serviceOrder => serviceOrder.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ServiceOrder>> GetByVehicleIdAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default) =>
        await context.ServiceOrders
            .AsNoTracking()
            .Where(serviceOrder => serviceOrder.VehicleId == vehicleId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(ServiceOrder serviceOrder, CancellationToken cancellationToken = default)
    {
        context.ServiceOrders.Add(serviceOrder);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsMissingReference(exception))
        {
            throw new ServiceOrderReferenceNotFoundException();
        }
    }

    private static bool IsMissingReference(DbUpdateException exception) =>
        exception.GetBaseException() is MySqlException { Number: (int)MySqlErrorCode.NoReferencedRow2 };
}
