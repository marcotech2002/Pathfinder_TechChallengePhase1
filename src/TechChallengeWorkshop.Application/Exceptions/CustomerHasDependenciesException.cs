namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class CustomerHasDependenciesException : Exception
{
    public CustomerHasDependenciesException()
        : base("The customer cannot be deleted because related records exist.")
    {
    }
}
