using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.ServiceOrderUnitTests;

public class ServiceOrderTests
{
    private readonly Guid _customerId = Guid.NewGuid();
    private readonly Guid _responsibleId = Guid.NewGuid();
    private readonly Vehicle _vehicle;

    public ServiceOrderTests() => _vehicle = new(_customerId, new Plate("ABC1234"), "Fiat", "Uno", 2010);

    [Fact]
    public void Open_WithValidData_StartsAsReceivedWithItsOwnIdentifier()
    {
        var before = DateTime.UtcNow;

        var first = new ServiceOrder(_customerId, _vehicle, _responsibleId);
        var second = new ServiceOrder(_customerId, _vehicle, _responsibleId);

        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(_customerId, first.CustomerId);
        Assert.Equal(_vehicle.Id, first.VehicleId);
        Assert.Equal(_responsibleId, first.ResponsibleId);
        Assert.Equal(ServiceOrderStatusEnum.Received, first.Status);
        Assert.InRange(first.OpenedAt, before, DateTime.UtcNow);
        Assert.True(first.IsOpen);
    }

    [Fact]
    public void Open_WithoutCustomer_Throws() =>
        Assert.Throws<CustomerNotIdentifiedException>(() => new ServiceOrder(Guid.Empty, _vehicle, _responsibleId));

    [Fact]
    public void Open_WithoutVehicle_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new ServiceOrder(_customerId, null!, _responsibleId));

    [Fact]
    public void Open_WithVehicleOfAnotherCustomer_Throws() =>
        Assert.Throws<VehicleNotOwnedByCustomerException>(
            () => new ServiceOrder(Guid.NewGuid(), _vehicle, _responsibleId));

    [Fact]
    public void Open_WithoutResponsible_Throws() =>
        Assert.Throws<ServiceOrderResponsibleNotIdentifiedException>(
            () => new ServiceOrder(_customerId, _vehicle, Guid.Empty));

    [Fact]
    public void Open_RecordsReceivedAsTheFirstStatusOfTheHistory()
    {
        var serviceOrder = new ServiceOrder(_customerId, _vehicle, _responsibleId);

        var first = Assert.Single(serviceOrder.StatusHistory);
        Assert.Equal(serviceOrder.Id, first.ServiceOrderId);
        Assert.Null(first.PreviousStatus);
        Assert.Equal(ServiceOrderStatusEnum.Received, first.Status);
        Assert.Equal(serviceOrder.OpenedAt, first.ChangedAt);
        Assert.Equal(_responsibleId, first.ResponsibleId);
    }

    public static TheoryData<ServiceOrderStatusEnum, ServiceOrderStatusEnum> EveryTransition()
    {
        var data = new TheoryData<ServiceOrderStatusEnum, ServiceOrderStatusEnum>();
        foreach (var from in Enum.GetValues<ServiceOrderStatusEnum>())
            foreach (var to in Enum.GetValues<ServiceOrderStatusEnum>().Append((ServiceOrderStatusEnum)99))
                data.Add(from, to);

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryTransition))]
    public void ChangeStatus_AcceptsOnlyTheTransitionsOfTheLifecycle(
        ServiceOrderStatusEnum from,
        ServiceOrderStatusEnum to)
    {
        var allowed = (from, to) is
            (ServiceOrderStatusEnum.Received, ServiceOrderStatusEnum.UnderDiagnosis)
            or (ServiceOrderStatusEnum.UnderDiagnosis, ServiceOrderStatusEnum.AwaitingApproval)
            or (ServiceOrderStatusEnum.AwaitingApproval, ServiceOrderStatusEnum.InProgress)
            or (ServiceOrderStatusEnum.InProgress, ServiceOrderStatusEnum.AwaitingApproval)
            or (ServiceOrderStatusEnum.InProgress, ServiceOrderStatusEnum.Paused)
            or (ServiceOrderStatusEnum.InProgress, ServiceOrderStatusEnum.Completed)
            or (ServiceOrderStatusEnum.Paused, ServiceOrderStatusEnum.InProgress)
            or (ServiceOrderStatusEnum.Completed, ServiceOrderStatusEnum.Delivered);
        var serviceOrder = InStatus(from);
        var changesBefore = serviceOrder.StatusHistory.Count;
        var mechanicId = Guid.NewGuid();

        if (!allowed)
        {
            Assert.Throws<InvalidServiceOrderStatusTransitionException>(
                () => serviceOrder.ChangeStatus(to, mechanicId));
            Assert.Equal(from, serviceOrder.Status);
            Assert.Equal(changesBefore, serviceOrder.StatusHistory.Count);
            return;
        }

        var before = DateTime.UtcNow;
        serviceOrder.ChangeStatus(to, mechanicId);

        Assert.Equal(to, serviceOrder.Status);
        Assert.Equal(to != ServiceOrderStatusEnum.Delivered, serviceOrder.IsOpen);
        Assert.Equal(_responsibleId, serviceOrder.ResponsibleId);
        Assert.Equal(changesBefore + 1, serviceOrder.StatusHistory.Count);
        var last = serviceOrder.StatusHistory.Last();
        Assert.Equal(from, last.PreviousStatus);
        Assert.Equal(to, last.Status);
        Assert.Equal(mechanicId, last.ResponsibleId);
        Assert.InRange(last.ChangedAt, before, DateTime.UtcNow);
    }

    [Theory]
    [InlineData(ServiceOrderStatusEnum.Received, "Recebida")]
    [InlineData(ServiceOrderStatusEnum.UnderDiagnosis, "Em diagnóstico")]
    [InlineData(ServiceOrderStatusEnum.AwaitingApproval, "Aguardando aprovação")]
    [InlineData(ServiceOrderStatusEnum.InProgress, "Em execução")]
    [InlineData(ServiceOrderStatusEnum.Paused, "Pausada")]
    [InlineData(ServiceOrderStatusEnum.Completed, "Finalizada")]
    [InlineData(ServiceOrderStatusEnum.Delivered, "Entregue")]
    public void ChangeStatus_WithTransitionNotAllowed_NamesTheStatusInPortuguese(
        ServiceOrderStatusEnum status,
        string name)
    {
        var exception = Assert.Throws<InvalidServiceOrderStatusTransitionException>(
            () => InStatus(status).ChangeStatus(status, Guid.NewGuid()));

        Assert.Equal($"A ordem de serviço não pode passar de {name} para {name}.", exception.Message);
    }

    [Fact]
    public void ChangeStatus_WithoutResponsible_ThrowsAndChangesNothing()
    {
        var serviceOrder = InStatus(ServiceOrderStatusEnum.Received);

        Assert.Throws<StatusChangeResponsibleNotIdentifiedException>(
            () => serviceOrder.ChangeStatus(ServiceOrderStatusEnum.UnderDiagnosis, Guid.Empty));

        Assert.Equal(ServiceOrderStatusEnum.Received, serviceOrder.Status);
        Assert.Single(serviceOrder.StatusHistory);
    }

    private ServiceOrder InStatus(ServiceOrderStatusEnum status)
    {
        ServiceOrderStatusEnum[] path = status switch
        {
            ServiceOrderStatusEnum.Received => [],
            ServiceOrderStatusEnum.UnderDiagnosis => [ServiceOrderStatusEnum.UnderDiagnosis],
            _ =>
            [
                ServiceOrderStatusEnum.UnderDiagnosis,
                ServiceOrderStatusEnum.AwaitingApproval,
                .. status switch
                {
                    ServiceOrderStatusEnum.AwaitingApproval => Array.Empty<ServiceOrderStatusEnum>(),
                    ServiceOrderStatusEnum.InProgress => [ServiceOrderStatusEnum.InProgress],
                    ServiceOrderStatusEnum.Delivered =>
                    [
                        ServiceOrderStatusEnum.InProgress,
                        ServiceOrderStatusEnum.Completed,
                        ServiceOrderStatusEnum.Delivered
                    ],
                    _ => [ServiceOrderStatusEnum.InProgress, status]
                }
            ]
        };

        var serviceOrder = new ServiceOrder(_customerId, _vehicle, _responsibleId);
        foreach (var next in path)
            serviceOrder.ChangeStatus(next, _responsibleId);

        return serviceOrder;
    }
}
