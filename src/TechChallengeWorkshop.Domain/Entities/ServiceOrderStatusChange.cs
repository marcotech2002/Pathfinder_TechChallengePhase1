using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Domain.Entities;

public sealed class ServiceOrderStatusChange : Entity
{
    public Guid ServiceOrderId { get; private set; }

    public ServiceOrderStatusEnum? PreviousStatus { get; private set; }

    public ServiceOrderStatusEnum Status { get; private set; }

    public DateTime ChangedAt { get; private set; }

    public Guid ResponsibleId { get; private set; }

    private ServiceOrderStatusChange()
    {
    }

    internal ServiceOrderStatusChange(
        Guid serviceOrderId,
        ServiceOrderStatusEnum? previousStatus,
        ServiceOrderStatusEnum status,
        DateTime changedAt,
        Guid responsibleId)
    {
        ServiceOrderId = serviceOrderId;
        PreviousStatus = previousStatus;
        Status = status;
        ChangedAt = changedAt;
        ResponsibleId = responsibleId;
    }
}
