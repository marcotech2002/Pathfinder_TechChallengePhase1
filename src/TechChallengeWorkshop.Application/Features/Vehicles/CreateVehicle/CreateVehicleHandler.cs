using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle
{
    public sealed class CreateVehicleHandler(IVehicleRepository vehicleRepository, IUnitOfWork unitOfWork)
    {
        public async Task<CreateVehicleResponse> HandleAsync(CreateVehicleCommand command, CancellationToken cancellationToken = default)
        {
            var vehicle = new Vehicle(
                command.CustomerId,
                new Plate(command.LicensePlate),
                command.Model,
                command.Brand,
                command.Year);
            await vehicleRepository.AddAsync(vehicle, cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
            return new CreateVehicleResponse(vehicle.Id);
        }
    }
}
