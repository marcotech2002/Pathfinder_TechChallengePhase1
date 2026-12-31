using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class VehicleNotOwnedByCustomerException()
    : DomainException("O veículo informado não pertence ao cliente.");

public sealed class ServiceOrderDiagnosisNotAllowedException()
    : DomainException("O diagnóstico só pode ser registrado com a ordem de serviço recebida ou em diagnóstico e antes do orçamento.");

public sealed class EmptyServiceOrderDiagnosisException()
    : DomainException("O diagnóstico é obrigatório.");

public sealed class ServiceOrderDiagnosisTooLongException(int maxLength)
    : DomainException($"O diagnóstico deve ter no máximo {maxLength} caracteres.");

public sealed class ServiceOrderDiagnosisWithoutItemsException()
    : DomainException("O diagnóstico deve ter pelo menos um serviço ou uma peça ou insumo.");

public sealed class DuplicateDiagnosedServiceException()
    : DomainException("O mesmo serviço foi informado mais de uma vez no diagnóstico.");

public sealed class DuplicateDiagnosedPartException()
    : DomainException("A mesma peça ou insumo foi informada mais de uma vez no diagnóstico.");

public sealed class InactiveDiagnosedServiceException()
    : DomainException("O serviço informado no diagnóstico está inativo.");

public sealed class InactiveDiagnosedPartException()
    : DomainException("A peça ou insumo informada no diagnóstico está inativa.");

public sealed class InvalidDiagnosedServiceQuantityException(int maxQuantity)
    : DomainException($"A quantidade do serviço deve ser um número inteiro entre 1 e {maxQuantity}.");

public sealed class InvalidDiagnosedPartQuantityException()
    : DomainException("A quantidade da peça ou insumo deve ser maior que zero.");

public sealed class ServiceOrderResponsibleNotIdentifiedException()
    : DomainException("O responsável pela abertura da ordem de serviço é obrigatório.");
