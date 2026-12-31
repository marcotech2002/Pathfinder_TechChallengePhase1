using System.ComponentModel.DataAnnotations;

namespace TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

// Services and Parts may be omitted; at least one item in either list is a domain rule
public sealed record RecordServiceOrderDiagnosisRequest(
    [Required(ErrorMessage = "O diagnóstico é obrigatório.")]
    string? Diagnosis,

    IReadOnlyList<DiagnosedServiceRequest>? Services,

    IReadOnlyList<DiagnosedPartRequest>? Parts);

public sealed record DiagnosedServiceRequest(
    [Required(ErrorMessage = "O ID do serviço é obrigatório.")]
    Guid? CatalogServiceId,

    [Required(ErrorMessage = "A quantidade do serviço é obrigatória.")]
    int? Quantity);

public sealed record DiagnosedPartRequest(
    [Required(ErrorMessage = "O ID da peça ou insumo é obrigatório.")]
    Guid? PartConsumableId,

    [Required(ErrorMessage = "A quantidade da peça ou insumo é obrigatória.")]
    decimal? Quantity);
