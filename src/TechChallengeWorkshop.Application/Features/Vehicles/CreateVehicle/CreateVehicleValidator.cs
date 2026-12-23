using TechChallengeWorkshop.Domain.Enums;   

namespace TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle
{
    public sealed class CreateVehicleValidator
    {
        public static void Validate(CreateVehicleCommand command)
        {
            if (string.IsNullOrWhiteSpace(command.LicensePlate))
            {
                throw new ArgumentException("License plate is required.");
            }
            if (string.IsNullOrWhiteSpace(command.Brand))
            {
                throw new ArgumentException("Brand is required.");
            }
            if (string.IsNullOrWhiteSpace(command.Model))
            {
                throw new ArgumentException("Model is required.");
            }
            if (command.Year < 1886 || command.Year > DateTime.Now.Year + 1) // The first car was invented in 1886
            {
                throw new ArgumentException($"Year must be between 1886 and {DateTime.Now.Year + 1}.");
            }
        }
    }
}