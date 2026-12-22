using TechChallengeWorkshop.Application.Features.Vehicles;  
using TechChallengeWorkshop.Application.Interfaces.Repositories;


namespace TechChallengeWorkshop.Application.Features.Vehicles.GetVehicles
{
    internal class GetVehiclesHandler
    {
        private readonly IVehicleRepository _vehicleRepository;
        public GetVehiclesHandler(IVehicleRepository vehicleRepository)
        {
            _vehicleRepository = vehicleRepository;
        }
        public async Task<IEnumerable<Vehicle>> Handle(CancellationToken cancellationToken)
        {
            var vehicles = await _vehicleRepository.GetAllAsync(cancellationToken);
            if (vehicles == null || !vehicles.Any())
                return Task.FromResult<VehicleResult?>(null);

            return new VehicleResult(
                vehicles.Id,
                vehicles.CustomerId,
                vehicles.LicensePlate,
                vehicles.Brand,
                vehicles.Model,
                vehicles.Year
            );
        }
    }
}