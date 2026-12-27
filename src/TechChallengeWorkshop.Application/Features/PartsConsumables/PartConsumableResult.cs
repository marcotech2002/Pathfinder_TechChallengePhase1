using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.PartsConsumables;

public sealed record PartConsumableResult(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    PartConsumableTypeEnum Type,
    decimal Price,
    bool IsActive)
{
    public static PartConsumableResult FromEntity(PartConsumable partConsumable) => new(
        partConsumable.Id,
        partConsumable.Code,
        partConsumable.Name,
        partConsumable.Description,
        partConsumable.Type,
        partConsumable.Price.Amount,
        partConsumable.IsActive);
}
