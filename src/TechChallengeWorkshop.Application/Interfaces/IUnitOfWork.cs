namespace TechChallengeWorkshop.Application.Interfaces;

// Repositories only stage changes. Handlers commit them all at once through this contract
public interface IUnitOfWork
{
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task CommitAsync(CancellationToken cancellationToken = default);
}
