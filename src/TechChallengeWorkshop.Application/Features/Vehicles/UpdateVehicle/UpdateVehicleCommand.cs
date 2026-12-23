namespace TechChallengeWorkshop.Application.Features.Vehicles.UpdateVehicle
{
    public sealed record UpdateVehicleCommand(
    string LicensePlate,
    string Brand,
    string Model,
    int Year);
}