using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class CustomerNotIdentifiedException : DomainException
{
    public CustomerNotIdentifiedException()
        : base("O ID do cliente é obrigatório.") { }
}

public sealed class EmptyVehicleModelException : DomainException
{
    public EmptyVehicleModelException()
        : base("O modelo do veículo é obrigatório.") { }
}

public sealed class VehicleModelTooLongException(int maxLength)
    : DomainException($"O modelo do veículo deve ter no máximo {maxLength} caracteres.");

public sealed class EmptyVehicleBrandException : DomainException
{
    public EmptyVehicleBrandException()
        : base("A marca do veículo é obrigatória.") { }
}

public sealed class VehicleBrandTooLongException(int maxLength)
    : DomainException($"A marca do veículo deve ter no máximo {maxLength} caracteres.");

public sealed class InvalidVehicleYearException(int minYear, int maxYear)
    : DomainException($"O ano do veículo deve estar entre {minYear} e {maxYear}.");
