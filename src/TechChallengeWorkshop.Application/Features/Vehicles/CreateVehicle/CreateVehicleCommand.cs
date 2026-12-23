using System;
using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle
{
    public sealed record CreateVehicleCommand(
        [Required(ErrorMessage = "O ID do cliente é obrigatório")]
        Guid CustomerId,

        [Required(ErrorMessage = "A marca é obrigatória")]
        string Brand,

        [Required(ErrorMessage = "O modelo é obrigatório")]
        string Model,

        [Required(ErrorMessage = "O ano é obrigatório")]
        [Range(1886, 9999, ErrorMessage = "O ano deve ser maior ou igual a 1886")]
        int Year,

        [Required(ErrorMessage = "A placa é obrigatória")]
        string LicensePlate
   )
   {
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var validationResults = new List<ValidationResult>();
            if (string.IsNullOrWhiteSpace(Brand))
            {
                validationResults.Add(new ValidationResult("A marca é obrigatória", new[] { nameof(Brand) }));
            }
            if (string.IsNullOrWhiteSpace(Model))
            {
                validationResults.Add(new ValidationResult("O modelo é obrigatório", new[] { nameof(Model) }));
            }
            if (Year < 1886)
            {
                validationResults.Add(new ValidationResult("O ano deve ser maior ou igual a 1886", new[] { nameof(Year) }));
            }
            return validationResults;
        }
    }

}
