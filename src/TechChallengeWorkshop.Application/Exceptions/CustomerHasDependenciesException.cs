namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class CustomerHasDependenciesException : Exception
{
    public CustomerHasDependenciesException()
        : base("O cliente não pode ser excluído porque existem registros relacionados.")
    {
    }
}
