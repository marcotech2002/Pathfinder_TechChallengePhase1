using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class NegativeQuantityException : DomainException
{
    public NegativeQuantityException()
        : base("A quantidade não pode ser negativa.") { }
}

public sealed class QuantityCeilingException : DomainException
{
    public QuantityCeilingException()
        : base("A quantidade deve ser menor ou igual a 9.999.999,999.") { }
}

public sealed class InvalidQuantityPrecisionException : DomainException
{
    public InvalidQuantityPrecisionException()
        : base("A quantidade deve ter no máximo três casas decimais.") { }
}
