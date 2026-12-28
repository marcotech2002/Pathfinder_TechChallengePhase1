using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.PartsConsumables.DeactivatePartConsumable;

public sealed class DeactivatePartConsumableHandler(
    IPartConsumableRepository repository,
    IUnitOfWork unitOfWork)
{
    // Returns false when the item does not exist. Deactivating an inactive item succeeds again
    public async Task<bool> HandleAsync(
        DeactivatePartConsumableCommand command,
        CancellationToken cancellationToken = default)
    {
        var partConsumable = await repository.GetByIdForUpdateAsync(command.Id, cancellationToken);
        if (partConsumable is null)
            return false;

        partConsumable.Deactivate();
        await unitOfWork.CommitAsync(cancellationToken);

        return true;
    }
}
