using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.PartsConsumables;

// Type and Price are nullable so that a missing field returns 400 instead of assuming a default value
public sealed record CreatePartConsumableRequest(
    [Required(ErrorMessage = "O código é obrigatório.")]
    [StringLength(PartConsumable.CodeMaxLength, ErrorMessage = "O código deve ter no máximo {1} caracteres.")]
    string Code,

    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(PartConsumable.NameMaxLength, ErrorMessage = "O nome deve ter no máximo {1} caracteres.")]
    string Name,

    [StringLength(PartConsumable.DescriptionMaxLength, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    string? Description,

    [Required(ErrorMessage = "O tipo é obrigatório.")]
    [EnumDataType(typeof(PartConsumableTypeEnum), ErrorMessage = "O tipo deve ser Part ou Consumable.")]
    PartConsumableTypeEnum? Type,

    [Required(ErrorMessage = "O preço é obrigatório.")]
    [Range(typeof(decimal), "0", "9999999999.99",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "O preço deve ser maior ou igual a zero e menor ou igual a 9.999.999.999,99.")]
    decimal? Price) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        PartConsumableRequestRules.Validate(Price);
}

public sealed record UpdatePartConsumableRequest(
    [Required(ErrorMessage = "O código é obrigatório.")]
    [StringLength(PartConsumable.CodeMaxLength, ErrorMessage = "O código deve ter no máximo {1} caracteres.")]
    string Code,

    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(PartConsumable.NameMaxLength, ErrorMessage = "O nome deve ter no máximo {1} caracteres.")]
    string Name,

    [StringLength(PartConsumable.DescriptionMaxLength, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    string? Description,

    [Required(ErrorMessage = "O tipo é obrigatório.")]
    [EnumDataType(typeof(PartConsumableTypeEnum), ErrorMessage = "O tipo deve ser Part ou Consumable.")]
    PartConsumableTypeEnum? Type,

    [Required(ErrorMessage = "O preço é obrigatório.")]
    [Range(typeof(decimal), "0", "9999999999.99",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "O preço deve ser maior ou igual a zero e menor ou igual a 9.999.999.999,99.")]
    decimal? Price) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        PartConsumableRequestRules.Validate(Price);
}

internal static class PartConsumableRequestRules
{
    public static IEnumerable<ValidationResult> Validate(decimal? price)
    {
        if (price is { } value && decimal.Round(value, 2) != value)
        {
            yield return new ValidationResult(
                "O preço deve ter no máximo duas casas decimais.",
                [nameof(CreatePartConsumableRequest.Price)]);
        }
    }
}
