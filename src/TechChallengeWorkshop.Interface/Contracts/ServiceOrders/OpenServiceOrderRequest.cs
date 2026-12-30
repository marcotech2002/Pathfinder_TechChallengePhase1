using System.ComponentModel.DataAnnotations;

namespace TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

public sealed record OpenServiceOrderRequest(
    [Required(ErrorMessage = "O ID do cliente é obrigatório.")]
    Guid? CustomerId,

    [Required(ErrorMessage = "O ID do veículo é obrigatório.")]
    Guid? VehicleId) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CustomerId == Guid.Empty)
            yield return new ValidationResult("O ID do cliente é obrigatório.", [nameof(CustomerId)]);

        if (VehicleId == Guid.Empty)
            yield return new ValidationResult("O ID do veículo é obrigatório.", [nameof(VehicleId)]);
    }
}
