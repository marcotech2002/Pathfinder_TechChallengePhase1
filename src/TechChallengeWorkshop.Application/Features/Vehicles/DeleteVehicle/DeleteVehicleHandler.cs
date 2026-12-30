using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.Vehicles.DeleteVehicle;

// Issue #6 requires keeping the service order history: a vehicle that has service orders is never deleted
public sealed class DeleteVehicleHandler(
    IVehicleRepository vehicleRepository,
    IServiceOrderRepository serviceOrderRepository,
    IUnitOfWork unitOfWork)
{
    // Returns false when the vehicle does not exist
    public async Task<bool> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await unitOfWork.BeginTransactionAsync(cancellationToken);

        var vehicle = await vehicleRepository.GetByIdWithLockAsync(id, cancellationToken);
        if (vehicle is null)
            return false;

        var serviceOrders = await serviceOrderRepository.GetByVehicleIdAsync(vehicle.Id, cancellationToken);
        if (serviceOrders.Count > 0)
            throw new VehicleWithServiceOrdersException();

        vehicleRepository.Delete(vehicle);
        await unitOfWork.CommitAsync(cancellationToken);

        return true;
    }
}
