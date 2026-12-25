namespace TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle;

// Field rules live in the request (HTTP 400 per field) and in the Vehicle entity (domain invariants)
public sealed record CreateVehicleCommand(
    Guid CustomerId,
    string LicensePlate,
    string Brand,
    string Model,
    int Year);
