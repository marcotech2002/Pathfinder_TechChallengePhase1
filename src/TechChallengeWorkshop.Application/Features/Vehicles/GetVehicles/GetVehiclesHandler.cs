using TechChallengeWorkshop.Application.Features.Vehicles;  
using TechChallengeWorkshop.Application.Interfaces.Repositories;


namespace TechChallengeWorkshop.Application.Features.Vehicles.GetVehicles
{
    public sealed class GetVehiclesHandler
    {
        private readonly IVehicleRepository _vehicleRepository;
        public GetVehiclesHandler(IVehicleRepository vehicleRepository)
        {
            _vehicleRepository = vehicleRepository;
        }
        public async Task<IReadOnlyList<VehicleResult>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var vehicles = await _vehicleRepository.GetAllAsync(cancellationToken);

            return vehicles
                .Select(VehicleResult.FromEntity)
                .ToArray();
        }
    }
}