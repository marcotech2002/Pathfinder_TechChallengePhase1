using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.ServiceOrders;

// The diagnosis with each item identified by its catalog data. Diagnosis is null and the lists are empty
// while no diagnosis was recorded
public sealed record ServiceOrderDiagnosisResult(
    Guid ServiceOrderId,
    ServiceOrderStatusEnum Status,
    string? Diagnosis,
    IReadOnlyList<DiagnosedServiceResult> Services,
    IReadOnlyList<DiagnosedPartResult> Parts)
{
    // The catalog lists must hold every service and part the order references (the foreign keys guarantee it)
    public static ServiceOrderDiagnosisResult FromEntity(
        ServiceOrder serviceOrder,
        IEnumerable<CatalogService> catalogServices,
        IEnumerable<PartConsumable> partsConsumables)
    {
        var servicesById = catalogServices.ToDictionary(service => service.Id);
        var partsById = partsConsumables.ToDictionary(part => part.Id);

        return new ServiceOrderDiagnosisResult(
            serviceOrder.Id,
            serviceOrder.Status,
            serviceOrder.Diagnosis,
            serviceOrder.Services
                .Select(item => new DiagnosedServiceResult(
                    item.Id,
                    item.CatalogServiceId,
                    servicesById[item.CatalogServiceId].Name,
                    item.Quantity,
                    item.UnitPrice.Amount))
                .OrderBy(item => item.Name)
                .ToList(),
            serviceOrder.Parts
                .Select(item =>
                {
                    var part = partsById[item.PartConsumableId];
                    return new DiagnosedPartResult(
                        item.Id,
                        item.PartConsumableId,
                        part.Code,
                        part.Name,
                        part.Type,
                        item.Quantity.Value,
                        item.UnitPrice.Amount);
                })
                .OrderBy(item => item.Name)
                .ToList());
    }
}

public sealed record DiagnosedServiceResult(
    Guid Id,
    Guid CatalogServiceId,
    string Name,
    short Quantity,
    decimal UnitPrice);

public sealed record DiagnosedPartResult(
    Guid Id,
    Guid PartConsumableId,
    string Code,
    string Name,
    PartConsumableTypeEnum Type,
    decimal Quantity,
    decimal UnitPrice);
