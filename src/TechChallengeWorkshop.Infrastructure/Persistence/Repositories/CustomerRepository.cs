using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _dbContext;

    public CustomerRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsByDocumentAsync(
        DocumentTypeEnum documentType,
        string documentNumber,
        CancellationToken cancellationToken,
        Guid? excludedCustomerId = null)
    {
        return _dbContext.Customers.AnyAsync(
            customer => customer.Document.Type == documentType
                && customer.Document.Number == documentNumber
                && (!excludedCustomerId.HasValue || customer.Id != excludedCustomerId.Value),
            cancellationToken);
    }

    public Task<List<Customer>> GetAsync(CancellationToken cancellationToken)
    {
        return _dbContext.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.Name)
            .ThenBy(customer => customer.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return _dbContext.Customers.AnyAsync(customer => customer.Id == id, cancellationToken);
    }

    public Task<Customer?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return _dbContext.Customers
            .AsNoTracking()
            .Include(customer => customer.Vehicles)
            .SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);
    }

    public Task<Customer?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return _dbContext.Customers
            .SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await _dbContext.Customers
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (customer is null)
            return false;

        _dbContext.Customers.Remove(customer);
        await SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task AddAsync(
        Customer customer,
        CancellationToken cancellationToken)
    {
        _dbContext.Customers.Add(customer);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (ContainsDuplicateKey(exception))
        {
            throw new CustomerConflictException();
        }
        catch (DbUpdateException exception) when (ContainsForeignKeyReference(exception))
        {
            throw new CustomerHasDependenciesException();
        }
    }

    private static bool ContainsDuplicateKey(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is MySqlException { Number: 1062 })
                return true;
        }

        return false;
    }

    private static bool ContainsForeignKeyReference(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is MySqlException { Number: 1451 })
                return true;
        }

        return false;
    }
}
