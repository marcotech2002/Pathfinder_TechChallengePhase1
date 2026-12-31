using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

public interface IServiceOrderRepository
{
    Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceOrder>> GetByVehicleIdAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default);

    void Add(ServiceOrder serviceOrder);
}
