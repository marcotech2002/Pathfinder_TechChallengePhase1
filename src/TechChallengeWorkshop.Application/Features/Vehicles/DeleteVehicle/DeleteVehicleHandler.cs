using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.Vehicles.DeleteVehicle;

// Physical delete for now, because service orders do not exist yet.
// Issue #6 requires keeping the service order history: when the service order arrives,
// its foreign key to the vehicle must use Restrict and this handler must answer 409 instead
public sealed class DeleteVehicleHandler(
    IVehicleRepository vehicleRepository,
    IUnitOfWork unitOfWork)
{
    // Returns false when the vehicle does not exist
    public async Task<bool> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(id, cancellationToken);
        if (vehicle is null)
            return false;

        vehicleRepository.Delete(vehicle);
        await unitOfWork.CommitAsync(cancellationToken);

        return true;
    }
}
