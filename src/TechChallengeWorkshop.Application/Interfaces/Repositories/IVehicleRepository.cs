using System.Threading.Tasks;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories
{
    public interface IVehicleRepository
    {
        Task<Vehicle> GetByLicensePlateAsync(string licensePlate);
        Task<Vehicle> GetByIdAsync(Guid id);
        Task<IEnumerable<Vehicle>> GetAllAsync(CancellationToken cancellationToken);
        Task AddAsync(Vehicle vehicle);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
    }
}