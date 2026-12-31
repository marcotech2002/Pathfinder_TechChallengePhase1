using TechChallengeWorkshop.Application.Features.Customers.GetCustomers;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.CustomerUnitTests;

public sealed class GetCustomersHandlerTests
{
    [Fact]
    public async Task Handle_WhenCustomersExist_ReturnsMappedResults()
    {
        var first = NewCustomer("Alpha Customer", "alpha@example.test");
        var second = NewCustomer("Beta Customer", "beta@example.test");
        var repository = new FakeCustomerRepository([first, second]);
        var handler = new GetCustomersHandler(repository);

        var results = await handler.Handle(CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Equal(first.Id, results[0].Id);
        Assert.Equal(first.Name, results[0].Name);
        Assert.Equal(first.Document.Number, results[0].DocumentNumber);
        Assert.Equal(second.Id, results[1].Id);
    }

    [Fact]
    public async Task Handle_WhenNoCustomersExist_ReturnsEmptyList()
    {
        var handler = new GetCustomersHandler(new FakeCustomerRepository([]));

        var results = await handler.Handle(CancellationToken.None);

        Assert.Empty(results);
    }

    private static Customer NewCustomer(string name, string email) => new(
        name,
        new Document("52998224725", DocumentTypeEnum.CPF),
        "+5511999999999",
        email);

    private sealed class FakeCustomerRepository(List<Customer> customers) : ICustomerRepository
    {
        public Task<bool> ExistsByDocumentAsync(
            DocumentTypeEnum documentType,
            string documentNumber,
            CancellationToken cancellationToken,
            Guid? excludedCustomerId = null) => Task.FromResult(false);

        public Task<List<Customer>> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(customers);

        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Customer?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken) =>
            Task.FromResult(customers.SingleOrDefault(customer => customer.Id == id));

        public Task<Customer?> GetByIdForUpdateAsync(
            Guid id,
            CancellationToken cancellationToken) =>
            Task.FromResult(customers.SingleOrDefault(customer => customer.Id == id));

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task AddAsync(Customer customer, CancellationToken cancellationToken)
        {
            customers.Add(customer);
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            var customer = customers.SingleOrDefault(item => item.Id == id);
            if (customer is null)
                return Task.FromResult(false);

            customers.Remove(customer);
            return Task.FromResult(true);
        }
    }
}
