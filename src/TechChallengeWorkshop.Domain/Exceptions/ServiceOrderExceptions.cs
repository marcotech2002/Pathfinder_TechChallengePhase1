using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class VehicleNotOwnedByCustomerException()
    : DomainException("O veículo informado não pertence ao cliente.");

public sealed class ServiceOrderResponsibleNotIdentifiedException()
    : DomainException("O responsável pela abertura da ordem de serviço é obrigatório.");
