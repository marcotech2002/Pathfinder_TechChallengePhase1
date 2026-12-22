using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Features.CatalogServices;

public sealed record CatalogServiceResult(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    int EstimatedTimeInMinutes)
{
    public static CatalogServiceResult FromEntity(CatalogService catalogService) => new(
        catalogService.Id,
        catalogService.Name,
        catalogService.Description,
        catalogService.Price.Amount,
        catalogService.EstimatedTimeInMinutes);
}
