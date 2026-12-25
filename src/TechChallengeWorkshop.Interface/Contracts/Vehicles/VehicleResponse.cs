using TechChallengeWorkshop.Application.Features.Vehicles;

namespace TechChallengeWorkshop.Interface.Contracts.Vehicles;

public sealed record VehicleResponse(
    Guid Id,
    Guid CustomerId,
    string LicensePlate,
    string Brand,
    string Model,
    int Year)
{
    public static VehicleResponse FromResult(VehicleResult result) => new(
        result.Id,
        result.CustomerId,
        result.LicensePlate,
        result.Brand,
        result.Model,
        result.Year);
}   