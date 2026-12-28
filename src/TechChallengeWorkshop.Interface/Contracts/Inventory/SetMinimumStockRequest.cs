using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Interface.Contracts.Inventory;

// Nullable so that a missing field returns 400 instead of assuming zero
public sealed record SetMinimumStockRequest(
    [Required(ErrorMessage = "O estoque mínimo é obrigatório.")]
    [Range(typeof(decimal), "0", "9999999.999",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "O estoque mínimo deve ser maior ou igual a zero e menor ou igual a 9.999.999,999.")]
    decimal? MinimumStock) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinimumStock is { } value && decimal.Round(value, Quantity.DecimalPlaces) != value)
        {
            yield return new ValidationResult(
                "O estoque mínimo deve ter no máximo três casas decimais.",
                [nameof(MinimumStock)]);
        }
    }
}
