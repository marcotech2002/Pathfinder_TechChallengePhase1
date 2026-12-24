using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle;

public sealed class CreateVehicleHandler(
    IVehicleRepository vehicleRepository,
    ICustomerRepository customerRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<VehicleResult> HandleAsync(
        CreateVehicleCommand command,
        CancellationToken cancellationToken = default)
    {
        var vehicle = new Vehicle(
            command.CustomerId,
            new Plate(command.LicensePlate),
            command.Brand,
            command.Model,
            command.Year);

        if (await customerRepository.GetByIdAsync(vehicle.CustomerId, cancellationToken) is null)
            throw new ValidationException("CustomerId: o cliente informado não existe.");

        if (await vehicleRepository.ExistsByLicensePlateAsync(vehicle.LicensePlate, cancellationToken: cancellationToken))
            throw new VehicleConflictException();

        vehicleRepository.Add(vehicle);
        await unitOfWork.CommitAsync(cancellationToken);

        return VehicleResult.FromEntity(vehicle);
    }
}
