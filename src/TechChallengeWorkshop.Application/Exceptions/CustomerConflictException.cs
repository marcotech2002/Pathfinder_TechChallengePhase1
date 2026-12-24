namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class CustomerConflictException()
    : ConflictException("Já existe um cliente com dados exclusivos conflitantes.");
