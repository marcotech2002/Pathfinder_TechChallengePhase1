namespace TechChallengeWorkshop.Application.Exceptions;

// HTTP 409: the request is valid, but the order's current state does not accept a diagnosis
public sealed class ServiceOrderNotInDiagnosisStageException()
    : ConflictException("O diagnóstico só pode ser registrado com a ordem de serviço recebida ou em diagnóstico e antes do orçamento.");
