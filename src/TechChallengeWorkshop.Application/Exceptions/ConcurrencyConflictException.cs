namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class ConcurrencyConflictException()
    : ConflictException("Os dados foram alterados por outra operação ao mesmo tempo. Nada foi gravado; tente novamente.");
