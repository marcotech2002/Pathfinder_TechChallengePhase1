using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Application.Interfaces.Security;

namespace TechChallengeWorkshop.Application.Features.Tracking.TrackServiceOrder;

// Public lookup used by the customer (issues #25, #26 and #27). The token is the only input:
// no identifier in the request can point to another order
public sealed class TrackServiceOrderHandler(
    IServiceOrderRepository serviceOrderRepository,
    ITrackingTokenService trackingTokenService)
{
    // Issued tokens have 43 characters. Anything much longer is rejected before hashing
    public const int TokenMaxLength = 128;

    // Returns null for a missing, malformed, unknown or replaced token, so the caller can answer
    // every case the same way and the response does not reveal which one it was
    public async Task<TrackingResult?> HandleAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > TokenMaxLength)
            return null;

        return await serviceOrderRepository.GetTrackingByTokenHashAsync(trackingTokenService.Hash(token), cancellationToken);
    }
}
