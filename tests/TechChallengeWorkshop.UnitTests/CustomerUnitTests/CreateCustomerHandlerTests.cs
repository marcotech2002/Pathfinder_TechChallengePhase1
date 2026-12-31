using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.Customers.CreateCustomer;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.UnitTests.CustomerUnitTests;

public sealed class CreateCustomerHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_PersistsCustomerAndReturnsResponse()
    {
        var repository = new FakeCustomerRepository();
        var handler = new CreateCustomerHandler(repository, new CreateCustomerValidator());
        var command = ValidCommand();

        var response = await handler.Handle(command, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal(command.Name, response.Name);
        Assert.Equal(DocumentTypeEnum.CPF, response.DocumentType);
        Assert.Equal("52998224725", response.DocumentNumber);
        Assert.Equal("+5511999999999", response.Phone);
        Assert.Equal(command.Email, response.Email);
        Assert.NotNull(repository.AddedCustomer);
    }

    [Fact]
    public async Task Handle_InvalidCpf_ThrowsDomainExceptionAndDoesNotPersist()
    {
        var repository = new FakeCustomerRepository();
        var handler = new CreateCustomerHandler(repository, new CreateCustomerValidator());
        var command = ValidCommand() with { DocumentNumber = "11111111111" };

        await Assert.ThrowsAsync<InvalidDocumentNumberException>(
            () => handler.Handle(command, CancellationToken.None));
        Assert.Null(repository.AddedCustomer);
    }

    [Fact]
    public async Task Handle_ExistingDocument_ThrowsConflictAndDoesNotPersist()
    {
        var repository = new FakeCustomerRepository { DocumentExists = true };
        var handler = new CreateCustomerHandler(repository, new CreateCustomerValidator());

        await Assert.ThrowsAsync<CustomerConflictException>(
            () => handler.Handle(ValidCommand(), CancellationToken.None));
        Assert.Null(repository.AddedCustomer);
    }

    private static CreateCustomerCommand ValidCommand() => new(
        "Ana Silva",
        DocumentTypeEnum.CPF,
        "529.982.247-25",
        "+55 (11) 99999-9999",
        $"ana-{Guid.NewGuid():N}@example.test");

    private sealed class FakeCustomerRepository : ICustomerRepository
    {
        public bool DocumentExists { get; init; }
        public Customer? AddedCustomer { get; private set; }

        public Task<bool> ExistsByDocumentAsync(
            DocumentTypeEnum documentType,
            string documentNumber,
            CancellationToken cancellationToken,
            Guid? excludedCustomerId = null) => Task.FromResult(DocumentExists);

        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Customer?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken) => Task.FromResult<Customer?>(null);

        public Task<Customer?> GetByIdForUpdateAsync(
            Guid id,
            CancellationToken cancellationToken) => Task.FromResult<Customer?>(null);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task AddAsync(Customer customer, CancellationToken cancellationToken)
        {
            AddedCustomer = customer;
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<List<Customer>> GetAsync(CancellationToken cancellationToken) => Task.FromResult<List<Customer>>([]);
    }
}


