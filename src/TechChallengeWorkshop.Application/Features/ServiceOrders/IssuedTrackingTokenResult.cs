namespace TechChallengeWorkshop.Application.Features.ServiceOrders;

// TrackingToken is the only copy of the new token: the attendant hands it to the customer
public sealed record IssuedTrackingTokenResult(Guid ServiceOrderId, string TrackingToken);
