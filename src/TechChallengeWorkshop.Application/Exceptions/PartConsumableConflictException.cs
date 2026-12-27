namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class PartConsumableConflictException()
    : ConflictException("Já existe uma peça ou insumo com este código.");
