using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Features.ServiceOrders.RecordServiceOrderDiagnosis;

public sealed class RecordServiceOrderDiagnosisHandler(
    IServiceOrderRepository serviceOrderRepository,
    ICatalogServiceRepository catalogServiceRepository,
    IPartConsumableRepository partConsumableRepository,
    IUnitOfWork unitOfWork)
{
    // Returns null when the service order does not exist
    public async Task<ServiceOrderDiagnosisResult?> HandleAsync(
        RecordServiceOrderDiagnosisCommand command,
        CancellationToken cancellationToken = default)
    {
        // The lock serializes this change with any other change to the same order (another diagnosis,
        // a status change), so the stage check below is still true when the commit happens
        await unitOfWork.BeginTransactionAsync(cancellationToken);

        var serviceOrder = await serviceOrderRepository.GetByIdWithDiagnosisForUpdateAsync(
            command.ServiceOrderId,
            cancellationToken);
        if (serviceOrder is null)
            return null;

        if (!serviceOrder.CanRecordDiagnosis)
            throw new ServiceOrderNotInDiagnosisStageException();

        // One query per catalog table, whatever the number of items
        var catalogServices = await catalogServiceRepository.GetByIdsAsync(
            command.Services.Select(item => item.CatalogServiceId).Distinct().ToList(),
            cancellationToken);
        var partsConsumables = await partConsumableRepository.GetByIdsAsync(
            command.Parts.Select(item => item.PartConsumableId).Distinct().ToList(),
            cancellationToken);

        var servicesById = catalogServices.ToDictionary(service => service.Id);
        var partsById = partsConsumables.ToDictionary(part => part.Id);

        var diagnosedServices = command.Services
            .Select((item, index) => new DiagnosedService(
                servicesById.GetValueOrDefault(item.CatalogServiceId)
                    ?? throw new ValidationException($"Services[{index}].CatalogServiceId: o serviço informado não existe."),
                item.Quantity))
            .ToList();
        var diagnosedParts = command.Parts
            .Select((item, index) => new DiagnosedPart(
                partsById.GetValueOrDefault(item.PartConsumableId)
                    ?? throw new ValidationException($"Parts[{index}].PartConsumableId: a peça ou insumo informada não existe."),
                item.Quantity))
            .ToList();

        // Inactive items, quantities, duplicates and the text are domain rules (HTTP 400)
        serviceOrder.RecordDiagnosis(command.Diagnosis, diagnosedServices, diagnosedParts);

        await unitOfWork.CommitAsync(cancellationToken);

        return ServiceOrderDiagnosisResult.FromEntity(serviceOrder, catalogServices, partsConsumables);
    }
}
