using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Interface.Contracts.CatalogServices;

// Same fields and rules as the creation; there is no Id: it comes from the route and cannot be changed
public sealed record UpdateCatalogServiceRequest(
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(CatalogService.NameMaxLength, ErrorMessage = "O nome deve ter no máximo {1} caracteres.")]
    string Name,

    [StringLength(CatalogService.DescriptionMaxLength, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    string? Description,

    [Range(typeof(decimal), "0.01", "9999999999.99",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "O preço deve ser maior que zero e menor ou igual a 9.999.999.999,99.")]
    decimal Price,

    [Range(1, int.MaxValue, ErrorMessage = "O tempo estimado, em minutos, deve ser maior que zero.")]
    int EstimatedTimeInMinutes) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (decimal.Round(Price, 2) != Price)
        {
            yield return new ValidationResult(
                "O preço deve ter no máximo duas casas decimais.",
                [nameof(Price)]);
        }
    }
}
