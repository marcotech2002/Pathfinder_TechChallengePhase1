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

        // The name stays unique even among removed services (ERD "nome UK"):
        // a removed service is reactivated instead of created again
        var sameName = await repository.GetByNameAsync(catalogService.Name, cancellationToken);
        if (sameName is { IsActive: true })
            throw new ConflictException("Já existe um serviço com este nome.");
        if (sameName is not null)
            throw new ConflictException(
                $"Existe um serviço removido com este nome (id {sameName.Id}). Reative-o em vez de criá-lo novamente.");

        repository.Add(catalogService);
        await unitOfWork.CommitAsync(cancellationToken);
        return CatalogServiceResult.FromEntity(catalogService);
    }
}
