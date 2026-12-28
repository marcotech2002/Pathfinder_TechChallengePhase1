using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.CatalogServices.UpdateCatalogService;

public sealed class UpdateCatalogServiceHandler(
    ICatalogServiceRepository repository,
    IUnitOfWork unitOfWork)
{
    // Returns null when no service has the given id
    public async Task<CatalogServiceResult?> HandleAsync(
        UpdateCatalogServiceCommand command,
        CancellationToken cancellationToken = default)
    {
        CatalogServiceCommandValidator.ThrowIfInvalid(command);

        // Tracked lookup: the changes below are saved by the commit
        var catalogService = await repository.GetByIdForUpdateAsync(command.Id, cancellationToken);
        if (catalogService is null)
            return null;

        catalogService.Update(
            command.Name,
            command.Description,
            new Money(command.Price),
            command.EstimatedTimeInMinutes);

        // The service may keep its own name; only another service with the same name is a conflict
        if (await repository.ExistsByNameAsync(catalogService.Name, catalogService.Id, cancellationToken))
            throw new ConflictException("Já existe um serviço com este nome.");

        await unitOfWork.CommitAsync(cancellationToken);
        return CatalogServiceResult.FromEntity(catalogService);
    }
}
