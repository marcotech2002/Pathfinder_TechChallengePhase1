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
                command.LicensePlate,
                command.Brand,
                command.Model,
                command.Year,
                command.CustomerId);
            await vehicleRepository.AddAsync(vehicle, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new CreateVehicleResponse(vehicle.Id);
        }
    }
}
