using TechChallengeWorkshop.Application.Features.Vehicles;

namespace TechChallengeWorkshop.Application.Features.Customers;

public sealed record CustomerDetailsResult(
    CustomerResult Customer,
    IReadOnlyList<VehicleResult> Vehicles);
