using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Application.Interfaces.Security;

namespace TechChallengeWorkshop.Application.Features.ServiceOrders.IssueTrackingToken;

// Issues a new tracking token for an order, for a customer who lost theirs or an order opened before
// tracking existed. The previous token stops working at once
public sealed class IssueTrackingTokenHandler(
    IServiceOrderRepository serviceOrderRepository,
    ITrackingTokenService trackingTokenService,
    IUnitOfWork unitOfWork)
{
    // Returns null when the service order does not exist
    public async Task<IssuedTrackingTokenResult?> HandleAsync(Guid serviceOrderId, CancellationToken cancellationToken = default)
    {
        var serviceOrder = await serviceOrderRepository.GetByIdForUpdateAsync(serviceOrderId, cancellationToken);
        if (serviceOrder is null)
            return null;

        var trackingToken = trackingTokenService.Generate();
        serviceOrder.AssignTrackingToken(trackingToken.Hash);
        await unitOfWork.CommitAsync(cancellationToken);

        return new IssuedTrackingTokenResult(serviceOrder.Id, trackingToken.Value);
    }
}
