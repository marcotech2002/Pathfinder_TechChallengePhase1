using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Features.Vehicles;

public sealed record VehicleResult(
    Guid Id,
    Guid CustomerId,
    string LicensePlate,
    string Brand,
    string Model,
    int Year)
{
    public static VehicleResult FromEntity(Vehicle vehicle) => new(
        vehicle.Id,
        vehicle.CustomerId,
        vehicle.LicensePlate.Number,
        vehicle.Manufacturer,
        vehicle.Model,
        vehicle.Year);
}