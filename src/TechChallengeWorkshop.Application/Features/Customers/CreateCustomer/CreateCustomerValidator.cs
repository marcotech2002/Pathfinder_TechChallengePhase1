using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.Customers.CreateCustomer;

public sealed class CreateCustomerValidator
{
    public IReadOnlyList<string> Validate(CreateCustomerCommand command)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(command.Name))
            errors.Add("Customer name is required.");
        else if (command.Name.Length > 150)
            errors.Add("Customer name cannot exceed 150 characters.");

        if (!Enum.IsDefined(command.DocumentType))
            errors.Add("Document type is invalid.");

        if (string.IsNullOrWhiteSpace(command.DocumentNumber))
            errors.Add("Document number is required.");

        if (string.IsNullOrWhiteSpace(command.Phone))
            errors.Add("Phone is required.");

        if (string.IsNullOrWhiteSpace(command.Email))
            errors.Add("Email is required.");
        else if (command.Email.Length > 254)
            errors.Add("Email cannot exceed 254 characters.");

        return errors;
    }
}