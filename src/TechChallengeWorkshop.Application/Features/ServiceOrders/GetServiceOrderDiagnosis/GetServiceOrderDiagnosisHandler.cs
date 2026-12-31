using TechChallengeWorkshop.Application.Interfaces.Repositories;

namespace TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderDiagnosis;

public sealed class GetServiceOrderDiagnosisHandler(
    IServiceOrderRepository serviceOrderRepository,
    ICatalogServiceRepository catalogServiceRepository,
    IPartConsumableRepository partConsumableRepository)
{
    // Returns null when the service order does not exist
    public async Task<ServiceOrderDiagnosisResult?> HandleAsync(Guid serviceOrderId, CancellationToken cancellationToken = default)
    {
        var serviceOrder = await serviceOrderRepository.GetByIdWithDiagnosisAsync(serviceOrderId, cancellationToken);
        if (serviceOrder is null)
            return null;

        // Names and codes come from the catalog in one query per table. Removed services and inactive
        // parts are still found, so a diagnosis keeps showing its items after a catalog change
        var catalogServices = await catalogServiceRepository.GetByIdsAsync(
            serviceOrder.Services.Select(item => item.CatalogServiceId).ToList(),
            cancellationToken);
        var partsConsumables = await partConsumableRepository.GetByIdsAsync(
            serviceOrder.Parts.Select(item => item.PartConsumableId).ToList(),
            cancellationToken);

        return ServiceOrderDiagnosisResult.FromEntity(serviceOrder, catalogServices, partsConsumables);
    }
}
