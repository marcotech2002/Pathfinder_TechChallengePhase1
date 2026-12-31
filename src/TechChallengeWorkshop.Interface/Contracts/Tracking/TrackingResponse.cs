using TechChallengeWorkshop.Application.Features.Tracking;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.Tracking;

public sealed record TrackingResponse(
    Guid ServiceOrderId,
    ServiceOrderStatusEnum Status,
    DateTime OpenedAt,
    string VehicleBrand,
    string VehicleModel)
{
    public static TrackingResponse FromResult(TrackingResult result) => new(
        result.ServiceOrderId,
        result.Status,
        result.OpenedAt,
        result.VehicleBrand,
        result.VehicleModel);
}
