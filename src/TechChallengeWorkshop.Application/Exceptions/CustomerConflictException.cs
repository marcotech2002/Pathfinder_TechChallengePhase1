namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class CustomerConflictException : Exception
{
    public CustomerConflictException()
        : base("Já existe um cliente com dados exclusivos conflitantes.")
    {
    }
}
