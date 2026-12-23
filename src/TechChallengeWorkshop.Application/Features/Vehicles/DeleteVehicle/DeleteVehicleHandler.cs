using System;
using System.Threading;
using System.Threading.Tasks;
using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.Vehicles.DeleteVehicle
{
    public sealed class DeleteVehicleHandler(IVehicleRepository vehicleRepository, IUnitOfWork unitOfWork)
    {
        public async Task<bool> HandleAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var vehicle = await vehicleRepository.GetByIdAsync(id, cancellationToken);

            if (vehicle is null)
            {
                return false;
            }

            vehicleRepository.Delete(vehicle);
            await unitOfWork.CommitAsync(cancellationToken);

            return true;
        }
    }
}