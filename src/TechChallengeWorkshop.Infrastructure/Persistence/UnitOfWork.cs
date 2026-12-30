using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Infrastructure.Persistence.Configurations;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence;

public sealed class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public Task BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        context.Database.BeginTransactionAsync(cancellationToken);

    // Saves all staged changes in a single database transaction
    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        // The default (WhenNeeded) let several MySQL commands run without a transaction,
        // so a failure in one of them kept the others saved
        context.Database.AutoTransactionBehavior = AutoTransactionBehavior.Always;

        try
        {
            await context.SaveChangesAsync(cancellationToken);

            if (context.Database.CurrentTransaction is { } transaction)
                await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsConcurrencyConflict(exception))
        {
            throw new ConcurrencyConflictException();
        }
    }

    // Another operation changed the same row, created the same inventory record first or caused a deadlock
    private static bool IsConcurrencyConflict(DbUpdateException exception) =>
        exception is DbUpdateConcurrencyException
        || exception.GetBaseException() is MySqlException mySqlException
            && (mySqlException.Number == (int)MySqlErrorCode.LockDeadlock
                || mySqlException.Number == (int)MySqlErrorCode.DuplicateKeyEntry
                    && mySqlException.Message.Contains(InventoryBalanceConfiguration.UniqueItemIndexName));
}
