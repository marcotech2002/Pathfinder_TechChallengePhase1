using TechChallengeWorkshop.Application.Features.ServiceOrders;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

public sealed record ServiceOrderDiagnosisResponse(
    Guid ServiceOrderId,
    ServiceOrderStatusEnum Status,
    string? Diagnosis,
    IReadOnlyList<DiagnosedServiceResponse> Services,
    IReadOnlyList<DiagnosedPartResponse> Parts)
{
    public static ServiceOrderDiagnosisResponse FromResult(ServiceOrderDiagnosisResult result) => new(
        result.ServiceOrderId,
        result.Status,
        result.Diagnosis,
        result.Services
            .Select(item => new DiagnosedServiceResponse(
                item.Id, item.CatalogServiceId, item.Name, item.Quantity, item.UnitPrice))
            .ToList(),
        result.Parts
            .Select(item => new DiagnosedPartResponse(
                item.Id, item.PartConsumableId, item.Code, item.Name, item.Type, item.Quantity, item.UnitPrice))
            .ToList());
}

public sealed record DiagnosedServiceResponse(
    Guid Id,
    Guid CatalogServiceId,
    string Name,
    short Quantity,
    decimal UnitPrice);

public sealed record DiagnosedPartResponse(
    Guid Id,
    Guid PartConsumableId,
    string Code,
    string Name,
    PartConsumableTypeEnum Type,
    decimal Quantity,
    decimal UnitPrice);
