using TechChallengeWorkshop.Application.Features.PartsConsumables;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.PartsConsumables;

public sealed record PartConsumableResponse(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    PartConsumableTypeEnum Type,
    decimal Price,
    bool IsActive)
{
    public static PartConsumableResponse FromResult(PartConsumableResult result) => new(
        result.Id,
        result.Code,
        result.Name,
        result.Description,
        result.Type,
        result.Price,
        result.IsActive);
}
