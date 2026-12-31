using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class VehicleNotOwnedByCustomerException()
    : DomainException("O veículo informado não pertence ao cliente.");

public sealed class ServiceOrderResponsibleNotIdentifiedException()
    : DomainException("O responsável pela abertura da ordem de serviço é obrigatório.");

public sealed class StatusChangeResponsibleNotIdentifiedException()
    : DomainException("O responsável pela mudança de status da ordem de serviço é obrigatório.");

public sealed class InvalidServiceOrderStatusTransitionException(
    ServiceOrderStatusEnum current,
    ServiceOrderStatusEnum requested)
    : DomainException($"A ordem de serviço não pode passar de {current.ToDisplayName()} para {requested.ToDisplayName()}.");
