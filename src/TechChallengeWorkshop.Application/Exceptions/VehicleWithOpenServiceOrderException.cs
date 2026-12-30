namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class VehicleWithOpenServiceOrderException()
    : ConflictException("Já existe uma ordem de serviço em aberto para este veículo.");
