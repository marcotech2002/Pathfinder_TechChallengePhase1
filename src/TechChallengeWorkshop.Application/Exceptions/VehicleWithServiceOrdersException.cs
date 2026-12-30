namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class VehicleWithServiceOrdersException()
    : ConflictException("O veículo possui ordens de serviço e não pode ser excluído.");
