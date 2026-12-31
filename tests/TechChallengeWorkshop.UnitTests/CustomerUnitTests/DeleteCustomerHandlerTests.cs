using TechChallengeWorkshop.Application.Features.Customers.DeleteCustomer;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.UnitTests.CustomerUnitTests;

public sealed class DeleteCustomerHandlerTests
{
    [Fact]
    public async Task Handle_WhenCustomerExists_ReturnsTrue()
    {
        var id = Guid.NewGuid();
        var repository = new FakeCustomerRepository(id);
        var handler = new DeleteCustomerHandler(repository);

        var deleted = await handler.Handle(id, CancellationToken.None);

        Assert.True(deleted);
        Assert.Equal(id, repository.DeletedId);
    }

    [Fact]
    public async Task Handle_WhenCustomerDoesNotExist_ReturnsFalse()
    {
        var repository = new FakeCustomerRepository(null);
        var handler = new DeleteCustomerHandler(repository);

        var deleted = await handler.Handle(Guid.NewGuid(), CancellationToken.None);

        Assert.False(deleted);
        Assert.Null(repository.DeletedId);
    }

    private sealed class FakeCustomerRepository(Guid? existingId) : ICustomerRepository
    {
        public Guid? DeletedId { get; private set; }

        public Task<bool> ExistsByDocumentAsync(
            DocumentTypeEnum documentType,
            string documentNumber,
            CancellationToken cancellationToken,
            Guid? excludedCustomerId = null) => Task.FromResult(false);

        public Task<List<Customer>> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new List<Customer>());

        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult<Customer?>(null);

        public Task<Customer?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult<Customer?>(null);

        public Task AddAsync(Customer customer, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            if (id != existingId)
                return Task.FromResult(false);

            DeletedId = id;
            return Task.FromResult(true);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
