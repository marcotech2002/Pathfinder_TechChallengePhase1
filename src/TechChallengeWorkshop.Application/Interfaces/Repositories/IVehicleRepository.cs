using System.Threading.Tasks;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories
{
    public interface IVehicleRepository
    {
        Task<Vehicle?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<Vehicle?> GetByLicensePlateAsync(
            string licensePlate,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Vehicle>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Vehicle vehicle,
            CancellationToken cancellationToken = default);

        void Delete(Vehicle vehicle);
    }
}