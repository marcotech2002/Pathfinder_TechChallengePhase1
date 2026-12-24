namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class CustomerHasDependenciesException()
    : ConflictException("O cliente não pode ser excluído porque existem registros relacionados.");
