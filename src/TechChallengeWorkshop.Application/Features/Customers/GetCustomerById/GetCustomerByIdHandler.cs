using TechChallengeWorkshop.Application.Features.Vehicles;
using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.Customers.GetCustomerById;

public sealed class GetCustomerByIdHandler
{
    private readonly ICustomerRepository _customers;

    public GetCustomerByIdHandler(ICustomerRepository customers)
    {
        _customers = customers;
    }

    public async Task<CustomerDetailsResult?> Handle(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await _customers.GetByIdAsync(id, cancellationToken);
        if (customer is null)
            return null;

        return new CustomerDetailsResult(
            new CustomerResult(
                customer.Id,
                customer.Name,
                customer.Document.Type,
                customer.Document.Number,
                customer.Phone,
                customer.Email,
                customer.RegistrationDate),
            customer.Vehicles.Select(VehicleResult.FromEntity).ToArray());
    }
}
