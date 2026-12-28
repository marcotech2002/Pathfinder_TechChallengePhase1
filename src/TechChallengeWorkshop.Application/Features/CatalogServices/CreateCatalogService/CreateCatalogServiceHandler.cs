using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;

public sealed class CreateCatalogServiceHandler(
    ICatalogServiceRepository repository,
    IUnitOfWork unitOfWork)
{
    public async Task<CatalogServiceResult> HandleAsync(
        CreateCatalogServiceCommand command,
        CancellationToken cancellationToken = default)
    {
        CatalogServiceCommandValidator.ThrowIfInvalid(command);

        var catalogService = new CatalogService(
            command.Name,
            command.Description,
            new Money(command.Price),
            command.EstimatedTimeInMinutes);

        if (await repository.ExistsByNameAsync(catalogService.Name, cancellationToken: cancellationToken))
            throw new ConflictException("Já existe um serviço com este nome.");

        repository.Add(catalogService);
        await unitOfWork.CommitAsync(cancellationToken);
        return CatalogServiceResult.FromEntity(catalogService);
    }
}
