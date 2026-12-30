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
}
