using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServices;

public sealed class GetCatalogServicesHandler(ICatalogServiceRepository repository)
{
    public async Task<IReadOnlyList<CatalogServiceResult>> HandleAsync(
        GetCatalogServicesQuery query,
        CancellationToken cancellationToken = default)
    {
        var catalogServices = await repository.GetAllActiveAsync(cancellationToken);

        return catalogServices.Select(CatalogServiceResult.FromEntity).ToArray();
    }
}
