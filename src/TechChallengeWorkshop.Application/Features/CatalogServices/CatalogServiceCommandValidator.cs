using System.ComponentModel.DataAnnotations;

namespace TechChallengeWorkshop.Application.Features.CatalogServices;

// Shared by the create and update handlers: checks the data annotations of a command
// and reports the first error as "Field: message"
internal static class CatalogServiceCommandValidator
{
    public static void ThrowIfInvalid(object command)
    {
        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(
            command,
            new ValidationContext(command),
            validationResults,
            validateAllProperties: true);

        if (isValid)
            return;

        var firstError = validationResults[0];
        var member = firstError.MemberNames.FirstOrDefault();
        var message = member is null
            ? firstError.ErrorMessage
            : $"{member}: {firstError.ErrorMessage}";
        throw new ValidationException(message ?? "Os dados informados são inválidos.");
    }
}
