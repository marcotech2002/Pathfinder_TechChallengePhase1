namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class VehicleConflictException()
    : ConflictException("Já existe um veículo com esta placa.");
