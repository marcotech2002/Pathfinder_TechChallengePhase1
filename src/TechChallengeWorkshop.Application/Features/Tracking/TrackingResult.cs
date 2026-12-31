using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.Tracking;

// Only what the customer needs to follow the order (issue #26): no CPF/CNPJ, name, contact data or plate
public sealed record TrackingResult(
    Guid ServiceOrderId,
    ServiceOrderStatusEnum Status,
    DateTime OpenedAt,
    string VehicleBrand,
    string VehicleModel);
