using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Domain.Entities;

public sealed class ServiceOrder : Entity
{
    public Guid CustomerId { get; private set; }

    public Guid VehicleId { get; private set; }

    public Guid ResponsibleId { get; private set; }

    public ServiceOrderStatusEnum Status { get; private set; }

    public DateTime OpenedAt { get; private set; }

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
    }
}
