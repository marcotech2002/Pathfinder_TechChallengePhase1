namespace TechChallengeWorkshop.Application.Features.ServiceOrders.OpenServiceOrder;

public sealed record OpenServiceOrderCommand(
    Guid CustomerId,
    Guid VehicleId,
    Guid ResponsibleId);
