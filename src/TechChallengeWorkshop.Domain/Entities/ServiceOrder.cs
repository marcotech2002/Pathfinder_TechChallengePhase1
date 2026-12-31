using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Domain.Entities;

public sealed class ServiceOrder : Entity
{
    private static readonly Dictionary<ServiceOrderStatusEnum, ServiceOrderStatusEnum[]> AllowedTransitions = new()
    {
        [ServiceOrderStatusEnum.Received] = [ServiceOrderStatusEnum.UnderDiagnosis],
        [ServiceOrderStatusEnum.UnderDiagnosis] = [ServiceOrderStatusEnum.AwaitingApproval],
        [ServiceOrderStatusEnum.AwaitingApproval] = [ServiceOrderStatusEnum.InProgress],
        [ServiceOrderStatusEnum.InProgress] =
        [
            ServiceOrderStatusEnum.AwaitingApproval,
            ServiceOrderStatusEnum.Paused,
            ServiceOrderStatusEnum.Completed
        ],
        [ServiceOrderStatusEnum.Paused] = [ServiceOrderStatusEnum.InProgress],
        [ServiceOrderStatusEnum.Completed] = [ServiceOrderStatusEnum.Delivered],
        [ServiceOrderStatusEnum.Delivered] = []
    };

    private readonly List<ServiceOrderStatusChange> _statusHistory = [];

    public Guid CustomerId { get; private set; }

    public Guid VehicleId { get; private set; }

    public Guid ResponsibleId { get; private set; }

    public ServiceOrderStatusEnum Status { get; private set; }

    public DateTime OpenedAt { get; private set; }

    public IReadOnlyCollection<ServiceOrderStatusChange> StatusHistory => _statusHistory.AsReadOnly();

    public bool IsOpen => Status != ServiceOrderStatusEnum.Delivered;

    private ServiceOrder()
    {
    }

    public ServiceOrder(Guid customerId, Vehicle vehicle, Guid responsibleId)
    {
        ArgumentNullException.ThrowIfNull(vehicle);

        if (customerId == Guid.Empty)
            throw new CustomerNotIdentifiedException();

        if (vehicle.CustomerId != customerId)
            throw new VehicleNotOwnedByCustomerException();

        if (responsibleId == Guid.Empty)
            throw new ServiceOrderResponsibleNotIdentifiedException();

        CustomerId = customerId;
        VehicleId = vehicle.Id;
        ResponsibleId = responsibleId;
        Status = ServiceOrderStatusEnum.Received;
        OpenedAt = DateTime.UtcNow;

        _statusHistory.Add(new ServiceOrderStatusChange(Id, null, Status, OpenedAt, responsibleId));
    }

    public void ChangeStatus(ServiceOrderStatusEnum status, Guid responsibleId)
    {
        if (responsibleId == Guid.Empty)
            throw new StatusChangeResponsibleNotIdentifiedException();

        if (!AllowedTransitions[Status].Contains(status))
            throw new InvalidServiceOrderStatusTransitionException(Status, status);

        _statusHistory.Add(new ServiceOrderStatusChange(Id, Status, status, DateTime.UtcNow, responsibleId));
        Status = status;
    }
}
