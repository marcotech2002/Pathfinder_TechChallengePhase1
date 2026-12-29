using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.CatalogServices.RemoveCatalogService;

public sealed class RemoveCatalogServiceHandler(
    ICatalogServiceRepository repository,
    IUnitOfWork unitOfWork)
{
    // Returns false when the service does not exist or was already removed: either way it is not in the catalog.
    // The record is only deactivated, so quotes and work orders that reference it keep their recorded values
    public async Task<bool> HandleAsync(
        RemoveCatalogServiceCommand command,
        CancellationToken cancellationToken = default)
    {
        var catalogService = await repository.GetByIdForUpdateAsync(command.Id, cancellationToken);
        if (catalogService is not { IsActive: true })
            return false;

        catalogService.Deactivate();
        await unitOfWork.CommitAsync(cancellationToken);

        return true;
    }
}
