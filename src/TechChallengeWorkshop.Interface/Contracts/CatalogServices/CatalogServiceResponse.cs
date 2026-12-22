using TechChallengeWorkshop.Application.Features.CatalogServices;

namespace TechChallengeWorkshop.Interface.Contracts.CatalogServices;

public sealed record CatalogServiceResponse(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    int EstimatedTimeInMinutes)
{
    public static CatalogServiceResponse FromResult(CatalogServiceResult result) => new(
        result.Id,
        result.Name,
        result.Description,
        result.Price,
        result.EstimatedTimeInMinutes);
}
