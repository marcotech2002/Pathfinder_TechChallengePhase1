using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeworkshop.Application.Features.Vehicles;

namespace TechChallengeWorkshop.Application.Features.Vehicles.GetVehicleById
{
	public sealed class GetVehicleByIdHandler
	{
		private readonly IVehicleRepository _vehicleRepository;
		public GetVehicleByIdHandler(IVehicleRepository vehicleRepository)
		{
			_vehicleRepository = vehicleRepository;
		}
		public Task<VehicleResult?> Handle(Guid id, CancellationToken cancellationToken)
		{
			var vehicle = _vehicleRepository.GetByIdAsync(id, cancellationToken);
			if (vehicle == null)
				return Task.FromResult<VehicleResult?>(null);

			return new VehicleResult(
				vehicle.Id,
				vehicle.CustomerId,
				vehicle.LicensePlate,
				vehicle.Brand,
				vehicle.Model,
				vehicle.Year
			);
		}
	}
}