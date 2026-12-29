using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.Customers.CreateCustomer;
using TechChallengeWorkshop.Application.Features.Vehicles;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.Customers.UpdateCustomer;

public sealed class UpdateCustomerHandler
{
    private readonly ICustomerRepository _customers;
    private readonly CreateCustomerValidator _validator;

    public UpdateCustomerHandler(
        ICustomerRepository customers,
        CreateCustomerValidator validator)
    {
        _customers = customers;
        _validator = validator;
    }

    public async Task<CustomerResult?> Handle(
        UpdateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        var customer = await _customers.GetByIdForUpdateAsync(
            command.Id,
            cancellationToken);

        if (customer is null)
            return null;

        var validationCommand = new CreateCustomerCommand(
            command.Name,
            command.DocumentType,
            command.DocumentNumber,
            command.Phone,
            command.Email);
        var errors = _validator.Validate(validationCommand);
        if (errors.Count > 0)
            throw new ValidationException(string.Join(" ", errors));

        var document = new Document(command.DocumentNumber, command.DocumentType);
        var documentExists = await _customers.ExistsByDocumentAsync(
            document.Type,
            document.Number,
            cancellationToken,
            command.Id);

        if (documentExists)
            throw new CustomerConflictException();

        customer.UpdateDetails(
            command.Name,
            document,
            command.Phone,
            command.Email);

        await _customers.SaveChangesAsync(cancellationToken);

        return new CustomerResult(
            customer.Id,
            customer.Name,
            customer.Document.Type,
            customer.Document.Number,
            customer.Phone,
            customer.Email,
            customer.RegistrationDate,
            customer.Vehicles.Select(VehicleResult.FromEntity).ToArray());
    }
}
