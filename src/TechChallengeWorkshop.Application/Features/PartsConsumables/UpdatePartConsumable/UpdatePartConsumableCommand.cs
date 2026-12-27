using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.PartsConsumables.UpdatePartConsumable;

// The active status is not part of the update: it only changes through the deactivation
public sealed record UpdatePartConsumableCommand(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    PartConsumableTypeEnum Type,
    decimal Price);
