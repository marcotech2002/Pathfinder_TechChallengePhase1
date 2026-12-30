using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Interface.Contracts.Vehicles;

// The plate accepts 8 characters because the hyphen is optional on input (ABC-1234)
public sealed record CreateVehicleRequest(
    [Required(ErrorMessage = "O ID do cliente é obrigatório.")]
    Guid? CustomerId,

    [Required(ErrorMessage = "A placa é obrigatória.")]
    [StringLength(8, ErrorMessage = "A placa deve ter no máximo {1} caracteres.")]
    string LicensePlate,

    [Required(ErrorMessage = "A marca é obrigatória.")]
    [StringLength(Vehicle.BrandMaxLength, ErrorMessage = "A marca deve ter no máximo {1} caracteres.")]
    string Brand,

    [Required(ErrorMessage = "O modelo é obrigatório.")]
    [StringLength(Vehicle.ModelMaxLength, ErrorMessage = "O modelo deve ter no máximo {1} caracteres.")]
    string Model,

    int Year) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var error in VehicleRequestRules.Validate(CustomerId, Year))
            yield return error;

        foreach (var error in VehicleRequestRules.ValidatePlate(LicensePlate))
            yield return error;
    }
}

public sealed record UpdateVehicleRequest(
    [Required(ErrorMessage = "A placa é obrigatória.")]
    [StringLength(8, ErrorMessage = "A placa deve ter no máximo {1} caracteres.")]
    string LicensePlate,

    [Required(ErrorMessage = "A marca é obrigatória.")]
    [StringLength(Vehicle.BrandMaxLength, ErrorMessage = "A marca deve ter no máximo {1} caracteres.")]
    string Brand,

    [Required(ErrorMessage = "O modelo é obrigatório.")]
    [StringLength(Vehicle.ModelMaxLength, ErrorMessage = "O modelo deve ter no máximo {1} caracteres.")]
    string Model,

    int Year) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var error in VehicleRequestRules.Validate(customerId: null, Year))
            yield return error;

        foreach (var error in VehicleRequestRules.ValidatePlate(LicensePlate))
            yield return error;
    }
}

// The upper year limit moves every year, so it cannot be a [Range] attribute
internal static class VehicleRequestRules
{
    public static IEnumerable<ValidationResult> ValidatePlate(string plate)
    {
        try
        {
            _ = new Plate(plate);
            return [];
        }
        catch (DomainException exception)
        {
            return [new ValidationResult(exception.Message, [nameof(CreateVehicleRequest.LicensePlate)])];
        }
    }

    public static IEnumerable<ValidationResult> Validate(Guid? customerId, int year)
    {
        if (customerId == Guid.Empty)
        {
            yield return new ValidationResult(
                "O ID do cliente é obrigatório.",
                [nameof(CreateVehicleRequest.CustomerId)]);
        }

        var maxYear = Vehicle.MaxYear;
        if (year < Vehicle.MinYear || year > maxYear)
        {
            yield return new ValidationResult(
                $"O ano deve estar entre {Vehicle.MinYear} e {maxYear}.",
                [nameof(CreateVehicleRequest.Year)]);
        }
    }
}
