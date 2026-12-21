namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class CustomerConflictException : Exception
{
    public CustomerConflictException()
        : base("A customer with conflicting unique data already exists.")
    {
    }
}
