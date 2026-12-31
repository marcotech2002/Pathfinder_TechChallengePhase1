using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Interfaces.Repositories;

public interface ICustomerRepository
{
    Task<bool> ExistsByDocumentAsync(
        DocumentTypeEnum documentType,
        string documentNumber,
        CancellationToken cancellationToken,
        Guid? excludedCustomerId = null);

    Task<List<Customer>> GetAsync(
        CancellationToken cancellationToken);

    // Existence check only: it loads neither the customer nor its vehicles
    Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken);

    // Read-only: the returned customer is not tracked, so changes to it are not saved
    Task<Customer?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    // Tracked: use it when the customer will be changed and saved with SaveChangesAsync
    Task<Customer?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task AddAsync(
        Customer customer,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
