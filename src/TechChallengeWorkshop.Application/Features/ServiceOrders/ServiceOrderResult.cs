using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.ServiceOrders;

public sealed record ServiceOrderResult(
    Guid Id,
    Guid CustomerId,
    Guid VehicleId,
    Guid ResponsibleId,
    ServiceOrderStatusEnum Status,
    DateTime OpenedAt)
{
    public static ServiceOrderResult FromEntity(ServiceOrder serviceOrder) => new(
        serviceOrder.Id,
        serviceOrder.CustomerId,
        serviceOrder.VehicleId,
        serviceOrder.ResponsibleId,
        serviceOrder.Status,
        serviceOrder.OpenedAt);
}
