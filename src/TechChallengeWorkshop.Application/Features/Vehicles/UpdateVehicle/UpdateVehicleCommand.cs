namespace TechChallengeWorkshop.Application.Features.Vehicles.UpdateVehicle;

// The customer is not part of the update: a vehicle keeps its owner
public sealed record UpdateVehicleCommand(
    Guid Id,
    string LicensePlate,
    string Brand,
    string Model,
    int Year);
