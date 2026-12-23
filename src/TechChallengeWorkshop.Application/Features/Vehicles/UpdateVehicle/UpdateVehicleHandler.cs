using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.Vehicles;
using TechChallengeWorkshop.Application.Features.Vehicles.UpdateVehicle;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.ValueObjects;

public sealed class UpdateVehicleHandler(
    IVehicleRepository vehicleRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<VehicleResult?> HandleAsync(Guid id, UpdateVehicleCommand command, CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(id, cancellationToken);

        if (vehicle is null)
        {
            return null;
        }

        vehicle.Update(
            new Plate(command.LicensePlate),
            command.Model,
            command.Brand,
            command.Year);

        await unitOfWork.CommitAsync(cancellationToken);

        return VehicleResult.FromEntity(vehicle);
    }
}