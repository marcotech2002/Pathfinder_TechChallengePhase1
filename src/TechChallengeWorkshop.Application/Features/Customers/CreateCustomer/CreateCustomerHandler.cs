using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.Customers;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.Customers.CreateCustomer;

public sealed class CreateCustomerHandler
{
    private readonly ICustomerRepository _customers;
    private readonly CreateCustomerValidator _validator;

    public CreateCustomerHandler(
        ICustomerRepository customers,
        CreateCustomerValidator validator)
    {
        _customers = customers;
        _validator = validator;
    }

    public async Task<CustomerResult> Handle(
        CreateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        var errors = _validator.Validate(command);

        if (errors.Count > 0)
            throw new ValidationException(string.Join(" ", errors));

        var document = new Document(
            command.DocumentNumber,
            command.DocumentType);

        var documentExists = await _customers.ExistsByDocumentAsync(
            document.Type,
            document.Number,
            cancellationToken);

        if (documentExists)
            throw new CustomerConflictException();

        var customer = new Customer(
            command.Name,
            document,
            command.Phone,
            command.Email);

        await _customers.AddAsync(customer, cancellationToken);

        return new CustomerResult(
            customer.Id,
            customer.Name,
            customer.Document.Type,
            customer.Document.Number,
            customer.Phone,
            customer.Email,
            customer.RegistrationDate);
    }
}
