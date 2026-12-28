using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.CatalogServices.ReactivateCatalogService;

public sealed class ReactivateCatalogServiceHandler(
    ICatalogServiceRepository repository,
    IUnitOfWork unitOfWork)
{
    // Returns false only when the service does not exist. Reactivating an active service changes nothing,
    // so it succeeds without saving: the service ends up active either way
    public async Task<bool> HandleAsync(
        ReactivateCatalogServiceCommand command,
        CancellationToken cancellationToken = default)
    {
        var catalogService = await repository.GetByIdForUpdateAsync(command.Id, cancellationToken);
        if (catalogService is null)
            return false;

        if (!catalogService.IsActive)
        {
            catalogService.Reactivate();
            await unitOfWork.CommitAsync(cancellationToken);
        }

        return true;
    }
}
