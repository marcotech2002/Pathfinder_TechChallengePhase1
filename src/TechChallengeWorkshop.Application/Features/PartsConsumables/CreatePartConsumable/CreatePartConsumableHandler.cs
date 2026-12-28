using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.PartsConsumables.CreatePartConsumable;

public sealed class CreatePartConsumableHandler(
    IPartConsumableRepository repository,
    IUnitOfWork unitOfWork)
{
    public async Task<PartConsumableResult> HandleAsync(
        CreatePartConsumableCommand command,
        CancellationToken cancellationToken = default)
    {
        var partConsumable = new PartConsumable(
            command.Code,
            command.Name,
            command.Description,
            command.Type,
            new Money(command.Price));

        if (await repository.ExistsByCodeAsync(partConsumable.Code, cancellationToken: cancellationToken))
            throw new PartConsumableConflictException();

        repository.Add(partConsumable);
        await unitOfWork.CommitAsync(cancellationToken);

        return PartConsumableResult.FromEntity(partConsumable);
    }
}
