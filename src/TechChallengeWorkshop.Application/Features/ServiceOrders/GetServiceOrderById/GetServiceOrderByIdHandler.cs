using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderById;

public sealed class GetServiceOrderByIdHandler(IServiceOrderRepository serviceOrderRepository)
{
    public async Task<ServiceOrderResult?> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var serviceOrder = await serviceOrderRepository.GetByIdAsync(id, cancellationToken);

        return serviceOrder is null ? null : ServiceOrderResult.FromEntity(serviceOrder);
    }
}
