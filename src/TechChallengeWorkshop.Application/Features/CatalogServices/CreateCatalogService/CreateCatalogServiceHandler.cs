using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;

public sealed class CreateCatalogServiceHandler(
    ICatalogServiceRepository repository,
    IUnitOfWork unitOfWork)
{
    public async Task<CatalogServiceResponse> HandleAsync(
        CreateCatalogServiceCommand command,
        CancellationToken cancellationToken = default)
    {
        var catalogService = new CatalogService(
            command.Name,
            command.Description,
            new Money(command.Price),
            command.EstimatedTimeInMinutes);

        repository.Add(catalogService);
        await unitOfWork.CommitAsync(cancellationToken);

        return CatalogServiceResponse.FromEntity(catalogService);
    }
}
