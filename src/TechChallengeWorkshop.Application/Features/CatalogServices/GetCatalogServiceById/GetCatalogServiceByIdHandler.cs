using TechChallengeWorkshop.Application.Features.CatalogServices;
using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;

public sealed class GetCatalogServiceByIdHandler(ICatalogServiceRepository repository)
{
    public async Task<CatalogServiceResult?> HandleAsync(
        GetCatalogServiceByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var catalogService = await repository.GetByIdAsync(query.Id, cancellationToken);

        return catalogService is null ? null : CatalogServiceResult.FromEntity(catalogService);
    }
}
