using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Features.CatalogServices;

public sealed record CatalogServiceResponse(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    int EstimatedTimeInMinutes)
{
    public static CatalogServiceResponse FromEntity(CatalogService catalogService) => new(
        catalogService.Id,
        catalogService.Name,
        catalogService.Description,
        catalogService.Price.Amount,
        catalogService.EstimatedTimeInMinutes);
}
