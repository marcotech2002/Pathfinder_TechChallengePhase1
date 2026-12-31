using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class VehicleNotOwnedByCustomerException()
    : DomainException("O veículo informado não pertence ao cliente.");

// Guards against a raw token (or anything that is not a SHA-256 hash) being stored by mistake
public sealed class InvalidTrackingTokenHashException()
    : DomainException("O token de acompanhamento deve ser armazenado como hash SHA-256 em hexadecimal.");

public sealed class ServiceOrderResponsibleNotIdentifiedException()
    : DomainException("O responsável pela abertura da ordem de serviço é obrigatório.");
