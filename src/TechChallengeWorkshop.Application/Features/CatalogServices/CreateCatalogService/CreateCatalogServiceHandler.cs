using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.CatalogServices;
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
        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(
            command,
            new ValidationContext(command),
            validationResults,
            validateAllProperties: true);

        if (!isValid)
        {
            var firstError = validationResults[0];
            var member = firstError.MemberNames.FirstOrDefault();
            var message = member is null
                ? firstError.ErrorMessage
                : $"{member}: {firstError.ErrorMessage}";
            throw new ValidationException(message ?? "The command is invalid.");
        }

        var catalogService = new CatalogService(
            command.Name,
            command.Description,
            new Money(command.Price),
            command.EstimatedTimeInMinutes);

        if (await repository.ExistsByNameAsync(catalogService.Name, cancellationToken))
            throw new ConflictException("Já existe um serviço com este nome.");

        repository.Add(catalogService);
        await unitOfWork.CommitAsync(cancellationToken);
        return CatalogServiceResult.FromEntity(catalogService);
    }
}
