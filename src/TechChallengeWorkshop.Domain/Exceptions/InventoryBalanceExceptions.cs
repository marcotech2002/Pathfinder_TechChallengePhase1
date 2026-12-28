using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class InventoryPartConsumableNotIdentifiedException : DomainException
{
    public InventoryPartConsumableNotIdentifiedException()
        : base("O estoque deve estar relacionado a uma peça ou insumo.") { }
}

public sealed class ReservedQuantityExceedsPhysicalException : DomainException
{
    public ReservedQuantityExceedsPhysicalException()
        : base("A quantidade reservada não pode ser maior que a quantidade física.") { }
}
