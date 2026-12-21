using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.Customers.DeleteCustomer;

public sealed class DeleteCustomerHandler
{
    private readonly ICustomerRepository _customers;

    public DeleteCustomerHandler(ICustomerRepository customers)
    {
        _customers = customers;
    }

    public Task<bool> Handle(Guid id, CancellationToken cancellationToken)
    {
        return _customers.DeleteAsync(id, cancellationToken);
    }
}
