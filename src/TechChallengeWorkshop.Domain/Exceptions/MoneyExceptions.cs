using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class NegativeMoneyException : DomainException
{
    public NegativeMoneyException()
        : base("O valor monetário não pode ser negativo.") { }
}

public sealed class PriceCeilingException : DomainException
{
    public NegativeMoneyException()
            : base("O valor monetário não pode ser maior que 999.999.999.999,99.") { }
}

public sealed class InvalidMoneyPrecisionException : DomainException
{
    public InvalidMoneyPrecisionException()
        : base("O valor monetário deve ter no máximo duas casas decimais.") { }
}
