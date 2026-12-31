using TechChallengeWorkshop.Application.Features.ServiceOrders;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

// The service order plus the customer's tracking token, returned only when the order is opened
public sealed record OpenedServiceOrderResponse(
    Guid Id,
    Guid CustomerId,
    Guid VehicleId,
    Guid ResponsibleId,
    ServiceOrderStatusEnum Status,
    DateTime OpenedAt,
    string TrackingToken)
{
    public static OpenedServiceOrderResponse FromResult(OpenedServiceOrderResult result) => new(
        result.ServiceOrder.Id,
        result.ServiceOrder.CustomerId,
        result.ServiceOrder.VehicleId,
        result.ServiceOrder.ResponsibleId,
        result.ServiceOrder.Status,
        result.ServiceOrder.OpenedAt,
        result.TrackingToken);
}
