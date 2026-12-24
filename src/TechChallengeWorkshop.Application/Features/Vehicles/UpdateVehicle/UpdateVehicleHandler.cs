using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.Vehicles.UpdateVehicle;

public sealed class UpdateVehicleHandler(
    IVehicleRepository vehicleRepository,
    IUnitOfWork unitOfWork)
{
    // Returns null when the vehicle does not exist
    public async Task<VehicleResult?> HandleAsync(
        UpdateVehicleCommand command,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(command.Id, cancellationToken);
        if (vehicle is null)
            return null;

        var plate = new Plate(command.LicensePlate);
        if (await vehicleRepository.ExistsByLicensePlateAsync(plate, vehicle.Id, cancellationToken))
            throw new VehicleConflictException();

        vehicle.Update(plate, command.Brand, command.Model, command.Year);
        await unitOfWork.CommitAsync(cancellationToken);

        return VehicleResult.FromEntity(vehicle);
    }
}
