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

    Task<Customer?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task AddAsync(
        Customer customer,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
