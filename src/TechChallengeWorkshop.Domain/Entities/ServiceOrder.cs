using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities;

public sealed class ServiceOrder : Entity
{
    // Column "diagnostico" is TEXT in the ERD. The limit keeps it well inside a MySQL TEXT column
    public const int DiagnosisMaxLength = 4000;

    private readonly List<ServiceOrderServiceItem> _services = [];
    private readonly List<ServiceOrderPartItem> _parts = [];
    private readonly IReadOnlyCollection<ServiceOrderServiceItem> _servicesView;
    private readonly IReadOnlyCollection<ServiceOrderPartItem> _partsView;

    public Guid CustomerId { get; private set; }

    public Guid VehicleId { get; private set; }

    public Guid ResponsibleId { get; private set; }

    public ServiceOrderStatusEnum Status { get; private set; }

    public DateTime OpenedAt { get; private set; }

    // The mechanic's technical conclusion. The items below are what it requires
    public string? Diagnosis { get; private set; }

    public IReadOnlyCollection<ServiceOrderServiceItem> Services => _servicesView;

    public IReadOnlyCollection<ServiceOrderPartItem> Parts => _partsView;

    public bool IsOpen => Status != ServiceOrderStatusEnum.Delivered;

    // A diagnosis is recorded before the quote: while the order is Received or Under Diagnosis
    // and no quote includes its items yet. Additional repairs after that belong to issue #21
    public bool CanRecordDiagnosis =>
        Status is ServiceOrderStatusEnum.Received or ServiceOrderStatusEnum.UnderDiagnosis
        && _services.All(item => item.QuoteId is null)
        && _parts.All(item => item.QuoteId is null);

    private ServiceOrder()
    {
        _servicesView = _services.AsReadOnly();
        _partsView = _parts.AsReadOnly();
    }

    public ServiceOrder(Guid customerId, Vehicle vehicle, Guid responsibleId)
    {
        ArgumentNullException.ThrowIfNull(vehicle);

        _servicesView = _services.AsReadOnly();
        _partsView = _parts.AsReadOnly();

        if (customerId == Guid.Empty)
            throw new CustomerNotIdentifiedException();

        if (vehicle.CustomerId != customerId)
            throw new VehicleNotOwnedByCustomerException();

        if (responsibleId == Guid.Empty)
            throw new ServiceOrderResponsibleNotIdentifiedException();

        CustomerId = customerId;
        VehicleId = vehicle.Id;
        ResponsibleId = responsibleId;
        Status = ServiceOrderStatusEnum.Received;
        OpenedAt = DateTime.UtcNow;
    }

    // Records the diagnosis and its items, replacing a previous diagnosis that no quote uses yet.
    // It does not change the status (issue #19) and does not start any repair: items are created without a quote.
    // Everything is validated before anything is assigned, so a rejected diagnosis leaves the order unchanged
    public void RecordDiagnosis(
        string diagnosis,
        IReadOnlyCollection<DiagnosedService> services,
        IReadOnlyCollection<DiagnosedPart> parts)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(parts);

        if (!CanRecordDiagnosis)
            throw new ServiceOrderDiagnosisNotAllowedException();

        var trimmedDiagnosis = diagnosis?.Trim();
        if (string.IsNullOrEmpty(trimmedDiagnosis))
            throw new EmptyServiceOrderDiagnosisException();
        if (trimmedDiagnosis.Length > DiagnosisMaxLength)
            throw new ServiceOrderDiagnosisTooLongException(DiagnosisMaxLength);

        if (services.Count == 0 && parts.Count == 0)
            throw new ServiceOrderDiagnosisWithoutItemsException();

        var newServices = services.Select(CreateServiceItem).ToList();
        var newParts = parts.Select(CreatePartItem).ToList();

        if (newServices.DistinctBy(item => item.CatalogServiceId).Count() != newServices.Count)
            throw new DuplicateDiagnosedServiceException();
        if (newParts.DistinctBy(item => item.PartConsumableId).Count() != newParts.Count)
            throw new DuplicateDiagnosedPartException();

        Diagnosis = trimmedDiagnosis;
        _services.Clear();
        _services.AddRange(newServices);
        _parts.Clear();
        _parts.AddRange(newParts);
    }

    private ServiceOrderServiceItem CreateServiceItem(DiagnosedService diagnosed)
    {
        ArgumentNullException.ThrowIfNull(diagnosed?.Service);

        if (!diagnosed.Service.IsActive)
            throw new InactiveDiagnosedServiceException();
        if (diagnosed.Quantity is <= 0 or > short.MaxValue)
            throw new InvalidDiagnosedServiceQuantityException(short.MaxValue);

        return new ServiceOrderServiceItem(Id, diagnosed.Service, (short)diagnosed.Quantity);
    }

    private ServiceOrderPartItem CreatePartItem(DiagnosedPart diagnosed)
    {
        ArgumentNullException.ThrowIfNull(diagnosed?.Part);

        if (!diagnosed.Part.IsActive)
            throw new InactiveDiagnosedPartException();
        if (diagnosed.Quantity <= 0)
            throw new InvalidDiagnosedPartQuantityException();

        return new ServiceOrderPartItem(Id, diagnosed.Part, new Quantity(diagnosed.Quantity));
    }
}
