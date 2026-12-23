using System.Threading;
using System.Threading.Tasks;

namespace TechChallengeWorkshop.Application.Interfaces;

// Repositories only stage changes. Handlers commit them all at once through this contract
public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}