using System.Globalization;
using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class InvalidMovementQuantityException : DomainException
{
    public InvalidMovementQuantityException()
        : base("A quantidade movimentada deve ser maior que zero.") { }
}

public sealed class InvalidInventoryMovementTypeException : DomainException
{
    public InvalidInventoryMovementTypeException()
        : base("O tipo da movimentação deve ser entrada (Entry) ou saída (Exit).") { }
}

public sealed class EmptyMovementReasonException : DomainException
{
    public EmptyMovementReasonException()
        : base("O motivo da movimentação é obrigatório.") { }
}

public sealed class MovementReasonTooLongException(int maxLength)
    : DomainException($"O motivo da movimentação deve ter no máximo {maxLength} caracteres.");

public sealed class MovementResponsibleNotIdentifiedException : DomainException
{
    public MovementResponsibleNotIdentifiedException()
        : base("A movimentação deve ter um responsável.") { }
}

public sealed class InsufficientStockException(decimal requested, decimal available)
    : DomainException(string.Create(
        CultureInfo.InvariantCulture,
        $"Estoque disponível insuficiente: solicitado {requested:0.###}, disponível {available:0.###}."));

public sealed class ReservedQuantityExceedsWriteOffException : DomainException
{
    public ReservedQuantityExceedsWriteOffException()
        : base("A quantidade reservada informada não pode ser maior que a quantidade da baixa.") { }
}

public sealed class InsufficientReservedQuantityException(decimal requested, decimal reserved)
    : DomainException(string.Create(
        CultureInfo.InvariantCulture,
        $"Quantidade reservada insuficiente: solicitado {requested:0.###}, reservado {reserved:0.###}."));
