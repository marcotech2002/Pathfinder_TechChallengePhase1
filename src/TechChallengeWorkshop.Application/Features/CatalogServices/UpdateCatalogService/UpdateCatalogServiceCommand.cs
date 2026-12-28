using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Features.CatalogServices.UpdateCatalogService;

// Id comes from the route only: the identifier of a service cannot be changed
public sealed record UpdateCatalogServiceCommand(
    Guid Id,

    [property: Required(ErrorMessage = "O nome é obrigatório.")]
    [property: MaxLength(CatalogService.NameMaxLength, ErrorMessage = "O nome deve ter no máximo {1} caracteres.")]
    string Name,

    [property: MaxLength(CatalogService.DescriptionMaxLength, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    string? Description,

    [property: Range(typeof(decimal), "0.01", "9999999999.99",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "O preço deve ser maior que zero e menor ou igual a 9.999.999.999,99.")]
    decimal Price,

    [property: Range(1, int.MaxValue, ErrorMessage = "O tempo estimado, em minutos, deve ser maior que zero.")]
    int EstimatedTimeInMinutes) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (decimal.Round(Price, 2) != Price)
            yield return new ValidationResult("O preço deve ter no máximo duas casas decimais.", [nameof(Price)]);
    }
}
