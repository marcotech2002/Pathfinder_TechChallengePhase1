using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

// Only stages changes: the handler commits them through IUnitOfWork
public interface IVehicleRepository
{
    Task<Vehicle?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Vehicle?> GetByIdWithLockAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Vehicle>> GetAllAsync(CancellationToken cancellationToken = default);

    // exceptVehicleId lets an update keep its own plate without a false conflict
    Task<bool> ExistsByLicensePlateAsync(
        Plate licensePlate,
        Guid? exceptVehicleId = null,
        CancellationToken cancellationToken = default);

    void Add(Vehicle vehicle);

    void Delete(Vehicle vehicle);
}
