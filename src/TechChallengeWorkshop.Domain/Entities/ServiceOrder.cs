using System.Text.RegularExpressions;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Domain.Entities;

public sealed partial class ServiceOrder : Entity
{
    public const int TrackingTokenHashLength = 64;

    public Guid CustomerId { get; private set; }

    public Guid VehicleId { get; private set; }

    public Guid ResponsibleId { get; private set; }

    public ServiceOrderStatusEnum Status { get; private set; }

    public DateTime OpenedAt { get; private set; }

    // SHA-256 of the customer's tracking token, as 64 lowercase hexadecimal characters.
    // The token itself is never stored: it is shown once, when issued, and cannot be read again.
    // Null for orders opened before tracking existed, until a token is issued for them
    public string? TrackingTokenHash { get; private set; }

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

    // Links a new tracking token to this order. A previous token stops working at once,
    // so a customer who lost the token, or an attendant who suspects a leak, can get a new one.
    // Only the hash arrives here: generating and hashing the token is an application concern
    public void AssignTrackingToken(string tokenHash)
    {
        if (tokenHash is null || !TrackingTokenHashFormatRegex().IsMatch(tokenHash))
            throw new InvalidTrackingTokenHashException();

        TrackingTokenHash = tokenHash;
    }

    [GeneratedRegex("^[0-9a-f]{64}$")]
    private static partial Regex TrackingTokenHashFormatRegex();
}
