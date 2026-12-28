using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.PartsConsumables.UpdatePartConsumable;

public sealed class UpdatePartConsumableHandler(
    IPartConsumableRepository repository,
    IUnitOfWork unitOfWork)
{
    // Returns null when the item does not exist
    public async Task<PartConsumableResult?> HandleAsync(
        UpdatePartConsumableCommand command,
        CancellationToken cancellationToken = default)
    {
        var partConsumable = await repository.GetByIdForUpdateAsync(command.Id, cancellationToken);
        if (partConsumable is null)
            return null;

        var code = PartConsumable.NormalizeCode(command.Code);
        if (await repository.ExistsByCodeAsync(code, partConsumable.Id, cancellationToken))
            throw new PartConsumableConflictException();

        partConsumable.Update(code, command.Name, command.Description, command.Type, new Money(command.Price));
        await unitOfWork.CommitAsync(cancellationToken);

        return PartConsumableResult.FromEntity(partConsumable);
    }
}
