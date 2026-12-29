using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;

public sealed class GetCatalogServiceByIdHandler(ICatalogServiceRepository repository)
{
    public async Task<CatalogServiceResult?> HandleAsync(
        GetCatalogServiceByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var catalogService = await repository.GetByIdAsync(query.Id, cancellationToken);

        // A removed service is no longer part of the catalog, so it is reported as not found
        return catalogService is { IsActive: true } ? CatalogServiceResult.FromEntity(catalogService) : null;
    }
}
