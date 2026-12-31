using TechChallengeWorkshop.Application.Features.ServiceOrders;

namespace TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

public sealed record TrackingTokenResponse(Guid ServiceOrderId, string TrackingToken)
{
    public static TrackingTokenResponse FromResult(IssuedTrackingTokenResult result) =>
        new(result.ServiceOrderId, result.TrackingToken);
}
