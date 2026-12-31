using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

public interface IServiceOrderRepository
{
    Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Read-only, with the diagnosed services and parts
    Task<ServiceOrder?> GetByIdWithDiagnosisAsync(Guid id, CancellationToken cancellationToken = default);

    // Tracked, with the diagnosed items, and locked (SELECT ... FOR UPDATE) until the transaction ends,
    // so two simultaneous changes to the same order run one after the other. Requires an open transaction
    Task<ServiceOrder?> GetByIdWithDiagnosisForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceOrder>> GetByVehicleIdAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default);

    void Add(ServiceOrder serviceOrder);
}
