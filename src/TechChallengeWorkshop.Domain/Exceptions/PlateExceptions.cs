using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class EmptyPlateException : DomainException
{
    public EmptyPlateException()
        : base("O número da placa do veículo é obrigatório.") { }
}

public sealed class InvalidPlateException : DomainException
{
    public InvalidPlateException()
        : base("O número da placa informado não é válido. Use o formato ABC1234 ou ABC1D23.") { }
}
