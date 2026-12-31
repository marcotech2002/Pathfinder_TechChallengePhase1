namespace TechChallengeWorkshop.Application.Features.ServiceOrders.RecordServiceOrderDiagnosis;

public sealed record RecordServiceOrderDiagnosisCommand(
    Guid ServiceOrderId,
    string Diagnosis,
    IReadOnlyList<DiagnosedServiceInput> Services,
    IReadOnlyList<DiagnosedPartInput> Parts);

public sealed record DiagnosedServiceInput(Guid CatalogServiceId, int Quantity);

public sealed record DiagnosedPartInput(Guid PartConsumableId, decimal Quantity);
