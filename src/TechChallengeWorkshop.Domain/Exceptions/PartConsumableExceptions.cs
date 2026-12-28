using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class EmptyPartConsumableCodeException : DomainException
{
    public EmptyPartConsumableCodeException()
        : base("O código da peça ou insumo é obrigatório.") { }
}

public sealed class PartConsumableCodeTooLongException(int maxLength)
    : DomainException($"O código da peça ou insumo deve ter no máximo {maxLength} caracteres.");

public sealed class EmptyPartConsumableNameException : DomainException
{
    public EmptyPartConsumableNameException()
        : base("O nome da peça ou insumo é obrigatório.") { }
}

public sealed class PartConsumableNameTooLongException(int maxLength)
    : DomainException($"O nome da peça ou insumo deve ter no máximo {maxLength} caracteres.");

public sealed class PartConsumableDescriptionTooLongException(int maxLength)
    : DomainException($"A descrição da peça ou insumo deve ter no máximo {maxLength} caracteres.");

public sealed class InvalidPartConsumableTypeException : DomainException
{
    public InvalidPartConsumableTypeException()
        : base("O tipo deve ser peça (Part) ou insumo (Consumable).") { }
}

public sealed class InactivePartConsumableException : DomainException
{
    public InactivePartConsumableException()
        : base("A peça ou insumo está inativo e não pode ser usado em novas reservas ou baixas.") { }
}
