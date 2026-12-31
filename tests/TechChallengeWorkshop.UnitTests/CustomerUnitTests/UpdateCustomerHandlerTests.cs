using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.Customers.CreateCustomer;
using TechChallengeWorkshop.Application.Features.Customers.UpdateCustomer;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.CustomerUnitTests;

public sealed class UpdateCustomerHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_UpdatesCustomerAndPreservesIdAndRegistrationDate()
    {
        var customer = NewCustomer();
        var originalId = customer.Id;
        var originalRegistrationDate = customer.RegistrationDate;
        var repository = new FakeCustomerRepository(customer);
        var handler = new UpdateCustomerHandler(repository, new CreateCustomerValidator());

        var result = await handler.Handle(ValidCommand(originalId), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(originalId, result.Id);
        Assert.Equal(originalId, customer.Id);
        Assert.Equal(originalRegistrationDate, result.RegistrationDate);
        Assert.Equal(originalRegistrationDate, customer.RegistrationDate);
        Assert.Equal("Ana Silva Atualizada", result.Name);
        Assert.Equal("+5511999999999", result.Phone);
        Assert.Equal("ana.updated@example.test", result.Email);
        Assert.True(repository.Saved);
    }

    [Fact]
    public async Task Handle_CustomerDoesNotExist_ReturnsNull()
    {
        var handler = new UpdateCustomerHandler(
            new FakeCustomerRepository(null),
            new CreateCustomerValidator());

        var result = await handler.Handle(ValidCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_DocumentBelongsToAnotherCustomer_ThrowsConflict()
    {
        var customer = NewCustomer();
        var repository = new FakeCustomerRepository(customer) { DocumentExists = true };
        var handler = new UpdateCustomerHandler(repository, new CreateCustomerValidator());

        await Assert.ThrowsAsync<CustomerConflictException>(
            () => handler.Handle(ValidCommand(customer.Id), CancellationToken.None));

        Assert.False(repository.Saved);
    }

    private static Customer NewCustomer() => new(
        "Jason",
        new Document("52998224725", DocumentTypeEnum.CPF),
        "+5516987654321",
        "jason@example.test");

    private static UpdateCustomerCommand ValidCommand(Guid id) => new(
        id,
        "Ana Silva Atualizada",
        DocumentTypeEnum.CPF,
        "529.982.247-25",
        "+55 (11) 99999-9999",
        "ana.updated@example.test");

    private sealed class FakeCustomerRepository(Customer? customer) : ICustomerRepository
    {
        public bool DocumentExists { get; init; }
        public bool Saved { get; private set; }

        public Task<bool> ExistsByDocumentAsync(
            DocumentTypeEnum documentType,
            string documentNumber,
            CancellationToken cancellationToken,
            Guid? excludedCustomerId = null) => Task.FromResult(DocumentExists);

        public Task<List<Customer>> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(customer is null
                ? new List<Customer>()
                : new List<Customer> { customer });

        // The real read-only lookup returns an untracked customer whose changes are never saved
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Update must load the customer with GetByIdForUpdateAsync.");

        public Task<Customer?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(customer?.Id == id ? customer : null);

        public Task AddAsync(Customer newCustomer, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            Saved = true;
            return Task.CompletedTask;
        }
    }
}
