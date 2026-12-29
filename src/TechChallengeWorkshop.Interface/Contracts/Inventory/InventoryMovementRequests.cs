using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Interface.Contracts.Inventory;

// Type and Quantity are nullable so that a missing field returns 400 instead of assuming a default value.
// The date and the responsible user are not accepted here: the server sets them
public sealed record RegisterInventoryMovementRequest(
    [Required(ErrorMessage = "O tipo é obrigatório.")]
    [EnumDataType(typeof(InventoryMovementTypeEnum), ErrorMessage = "O tipo deve ser Entry ou Exit.")]
    InventoryMovementTypeEnum? Type,

    [Required(ErrorMessage = "A quantidade é obrigatória.")]
    [Range(typeof(decimal), "0.001", "9999999.999",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "A quantidade deve ser maior que zero e menor ou igual a 9.999.999,999.")]
    decimal? Quantity,

    [Required(ErrorMessage = "O motivo é obrigatório.")]
    [StringLength(InventoryMovement.ReasonMaxLength, ErrorMessage = "O motivo deve ter no máximo {1} caracteres.")]
    string Reason) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        MovementRequestRules.Validate(Quantity);
}

public sealed record WriteOffInventoryRequest(
    [Required(ErrorMessage = "A quantidade é obrigatória.")]
    [Range(typeof(decimal), "0.001", "9999999.999",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "A quantidade deve ser maior que zero e menor ou igual a 9.999.999,999.")]
    decimal? Quantity,

    [Required(ErrorMessage = "O motivo é obrigatório.")]
    [StringLength(InventoryMovement.ReasonMaxLength, ErrorMessage = "O motivo deve ter no máximo {1} caracteres.")]
    string Reason,

    // Part of the quantity that had been reserved. Only zero is accepted until reservations exist (Issue #16)
    decimal ReservedQuantity = 0) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        MovementRequestRules.Validate(Quantity);
}

internal static class MovementRequestRules
{
    public static IEnumerable<ValidationResult> Validate(decimal? quantity)
    {
        if (quantity is { } value && decimal.Round(value, Quantity.DecimalPlaces) != value)
        {
            yield return new ValidationResult(
                "A quantidade deve ter no máximo três casas decimais.",
                [nameof(RegisterInventoryMovementRequest.Quantity)]);
        }
    }
}
