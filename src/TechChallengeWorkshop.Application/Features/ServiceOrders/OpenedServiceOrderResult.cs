namespace TechChallengeWorkshop.Application.Features.ServiceOrders;

// TrackingToken is the only copy of the customer's token: the attendant hands it to the customer
public sealed record OpenedServiceOrderResult(ServiceOrderResult ServiceOrder, string TrackingToken);
