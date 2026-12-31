using TechChallengeWorkshop.Application.Features.Tracking;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

public interface IServiceOrderRepository
{
    Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Read-only projection for the public tracking lookup: one query that returns only the tracking data.
    // Expects the hash from ITrackingTokenService.Hash, never the token itself
    Task<TrackingResult?> GetTrackingByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    // Tracked: use it when the order will be changed and committed
    Task<ServiceOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceOrder>> GetByVehicleIdAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default);

    void Add(ServiceOrder serviceOrder);
}
