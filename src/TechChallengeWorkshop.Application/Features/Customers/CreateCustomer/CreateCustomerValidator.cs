using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.Customers.CreateCustomer;

public sealed class CreateCustomerValidator
{
    public IReadOnlyList<string> Validate(CreateCustomerCommand command)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(command.Name))
            errors.Add("O nome do cliente é obrigatório.");
        else if (command.Name.Length > 150)
            errors.Add("O nome do cliente não pode exceder 150 caracteres.");

        if (!Enum.IsDefined(command.DocumentType))
            errors.Add("O tipo do documento é inválido.");

        if (string.IsNullOrWhiteSpace(command.DocumentNumber))
            errors.Add("O número do documento é obrigatório.");

        if (string.IsNullOrWhiteSpace(command.Phone))
            errors.Add("O telefone é obrigatório.");

        if (string.IsNullOrWhiteSpace(command.Email))
            errors.Add("O e-mail é obrigatório.");
        else if (command.Email.Length > 254)
            errors.Add("O e-mail não pode exceder 254 caracteres.");

        return errors;
    }
}