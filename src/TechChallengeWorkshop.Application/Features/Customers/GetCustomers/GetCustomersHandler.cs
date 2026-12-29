using TechChallengeWorkshop.Application.Features.Vehicles;
using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.Customers.GetCustomers;

public sealed class GetCustomersHandler
{
    private readonly ICustomerRepository _customers;

    public GetCustomersHandler(ICustomerRepository customers)
    {
        _customers = customers;
    }

    public async Task<IReadOnlyList<CustomerResult>> Handle(
        CancellationToken cancellationToken)
    {
        var customers = await _customers.GetAsync(cancellationToken);

        return customers
            .Select(customer => new CustomerResult(
                customer.Id,
                customer.Name,
                customer.Document.Type,
                customer.Document.Number,
                customer.Phone,
                customer.Email,
                customer.RegistrationDate,
                customer.Vehicles.Select(VehicleResult.FromEntity).ToArray()))
            .ToArray();
    }
}
