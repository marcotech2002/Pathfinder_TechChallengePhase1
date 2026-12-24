using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.Vehicles.GetVehicles;

public sealed class GetVehiclesHandler(IVehicleRepository vehicleRepository)
{
    public async Task<IReadOnlyList<VehicleResult>> HandleAsync(CancellationToken cancellationToken = default)
    {
        var vehicles = await vehicleRepository.GetAllAsync(cancellationToken);

        return vehicles.Select(VehicleResult.FromEntity).ToArray();
    }
}
