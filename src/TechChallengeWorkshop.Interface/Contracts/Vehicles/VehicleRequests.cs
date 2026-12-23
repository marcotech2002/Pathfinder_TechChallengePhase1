using System.ComponentModel.DataAnnotations;

namespace TechChallengeWorkshop.Interface.Contracts.Vehicles;

public sealed record CreateVehicleRequest(
    [property: Required(ErrorMessage = "O ID do cliente é obrigatório.")]
    Guid CustomerId,

    [property: Required(ErrorMessage = "A marca é obrigatória.")]
    string Brand,

    [property: Required(ErrorMessage = "O modelo é obrigatório.")]
    string Model,

    [property: Range(1886, 9999, ErrorMessage = "O ano deve ser maior ou igual a 1886.")]
    int Year,

    [property: Required(ErrorMessage = "A placa é obrigatória.")]
    string LicensePlate);

public sealed record UpdateVehicleRequest(
    [property: Required(ErrorMessage = "A marca é obrigatória.")]
    string Brand,

    [property: Required(ErrorMessage = "O modelo é obrigatório.")]
    string Model,

    [property: Range(1886, 9999, ErrorMessage = "O ano deve ser maior ou igual a 1886.")]
    int Year,

    [property: Required(ErrorMessage = "A placa é obrigatória.")]
    string LicensePlate);