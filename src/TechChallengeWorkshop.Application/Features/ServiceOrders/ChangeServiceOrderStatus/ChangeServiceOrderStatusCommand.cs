using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.ServiceOrders.ChangeServiceOrderStatus;

public sealed record ChangeServiceOrderStatusCommand(
    Guid ServiceOrderId,
    ServiceOrderStatusEnum Status,
    Guid ResponsibleId);
