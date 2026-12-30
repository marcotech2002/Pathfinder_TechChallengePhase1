using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Interface.Contracts.Customers;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class BrazilianDocumentAttribute : ValidationAttribute
{
    public BrazilianDocumentAttribute()
        : base("O número do documento informado não é válido.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string number || string.IsNullOrWhiteSpace(number))
        {
            return ValidationResult.Success;
        }

        if (validationContext.ObjectInstance is not IDocumentRequest request ||
            !Enum.IsDefined(request.DocumentType))
        {
            return ValidationResult.Success;
        }

        try
        {
            _ = new Document(number, request.DocumentType);
            return ValidationResult.Success;
        }
        catch (DomainException exception)
        {
            return new ValidationResult(exception.Message);
        }
    }
}

public interface IDocumentRequest
{
    DocumentTypeEnum DocumentType { get; }
}
