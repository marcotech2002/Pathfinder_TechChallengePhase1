using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.PartsConsumables.GetPartsConsumables;

public sealed class GetPartsConsumablesHandler(IPartConsumableRepository repository)
{
    public async Task<IReadOnlyList<PartConsumableResult>> HandleAsync(
        GetPartsConsumablesQuery query,
        CancellationToken cancellationToken = default)
    {
        var partsConsumables = await repository.GetAllAsync(cancellationToken);

        return partsConsumables.Select(PartConsumableResult.FromEntity).ToArray();
    }
}
