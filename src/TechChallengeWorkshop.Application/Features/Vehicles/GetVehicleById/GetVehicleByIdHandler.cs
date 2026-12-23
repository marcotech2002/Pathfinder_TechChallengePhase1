using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Application.Features.Vehicles;

namespace TechChallengeWorkshop.Application.Features.Vehicles.GetVehicleById
{
    public sealed class GetVehicleByIdHandler(IVehicleRepository vehicleRepository)
    {
        public async Task<VehicleResult?> HandleAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var vehicle = await vehicleRepository.GetByIdAsync(id, cancellationToken);

            return vehicle is null
                ? null
                : VehicleResult.FromEntity(vehicle);
        }
    }
}