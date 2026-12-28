using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.PartsConsumables.GetPartConsumableById;

public sealed class GetPartConsumableByIdHandler(IPartConsumableRepository repository)
{
    public async Task<PartConsumableResult?> HandleAsync(
        GetPartConsumableByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var partConsumable = await repository.GetByIdAsync(query.Id, cancellationToken);

        return partConsumable is null ? null : PartConsumableResult.FromEntity(partConsumable);
    }
}
