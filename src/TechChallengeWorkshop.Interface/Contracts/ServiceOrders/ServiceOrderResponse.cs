using TechChallengeWorkshop.Application.Features.ServiceOrders;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

public sealed record ServiceOrderResponse(
    Guid Id,
    Guid CustomerId,
    Guid VehicleId,
    Guid ResponsibleId,
    ServiceOrderStatusEnum Status,
    DateTime OpenedAt)
{
    public static ServiceOrderResponse FromResult(ServiceOrderResult result) => new(
        result.Id,
        result.CustomerId,
        result.VehicleId,
        result.ResponsibleId,
        result.Status,
        result.OpenedAt);
}
