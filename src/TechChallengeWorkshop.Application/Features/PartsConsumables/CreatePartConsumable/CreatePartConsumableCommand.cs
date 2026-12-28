using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.PartsConsumables.CreatePartConsumable;

// Field rules live in the request (HTTP 400 per field) and in the PartConsumable entity (domain invariants)
public sealed record CreatePartConsumableCommand(
    string Code,
    string Name,
    string? Description,
    PartConsumableTypeEnum Type,
    decimal Price);
