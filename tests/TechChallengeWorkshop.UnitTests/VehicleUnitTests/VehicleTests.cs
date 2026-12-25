using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.VehicleUnitTests;

public class VehicleTests
{
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Plate AnyPlate = new("ABC1234");

    [Fact]
    public void Constructor_WithValidData_TrimsTextAndKeepsTheCustomer()
    {
        var vehicle = new Vehicle(CustomerId, AnyPlate, "  Fiat ", " Uno  ", 2010);

        Assert.NotEqual(Guid.Empty, vehicle.Id);
        Assert.Equal(CustomerId, vehicle.CustomerId);
        Assert.Equal(AnyPlate, vehicle.LicensePlate);
        Assert.Equal("Fiat", vehicle.Brand);
        Assert.Equal("Uno", vehicle.Model);
        Assert.Equal(2010, vehicle.Year);
    }

    [Fact]
    public void Constructor_WithEmptyCustomer_ThrowsCustomerNotIdentifiedException()
    {
        Assert.Throws<CustomerNotIdentifiedException>(
            () => new Vehicle(Guid.Empty, AnyPlate, "Fiat", "Uno", 2010));
    }

    [Fact]
    public void Constructor_WithoutPlate_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => new Vehicle(CustomerId, null!, "Fiat", "Uno", 2010));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithoutBrand_ThrowsEmptyVehicleBrandException(string? brand)
    {
        Assert.Throws<EmptyVehicleBrandException>(
            () => new Vehicle(CustomerId, AnyPlate, brand!, "Uno", 2010));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithoutModel_ThrowsEmptyVehicleModelException(string? model)
    {
        Assert.Throws<EmptyVehicleModelException>(
            () => new Vehicle(CustomerId, AnyPlate, "Fiat", model!, 2010));
    }

    [Fact]
    public void Constructor_WithTextAtMaxLength_IsAccepted()
    {
        var vehicle = new Vehicle(
            CustomerId,
            AnyPlate,
            new string('b', Vehicle.BrandMaxLength),
            new string('m', Vehicle.ModelMaxLength),
            2010);

        Assert.Equal(Vehicle.BrandMaxLength, vehicle.Brand.Length);
        Assert.Equal(Vehicle.ModelMaxLength, vehicle.Model.Length);
    }

    [Fact]
    public void Constructor_WithBrandTooLong_ThrowsVehicleBrandTooLongException()
    {
        Assert.Throws<VehicleBrandTooLongException>(
            () => new Vehicle(CustomerId, AnyPlate, new string('b', Vehicle.BrandMaxLength + 1), "Uno", 2010));
    }

    [Fact]
    public void Constructor_WithModelTooLong_ThrowsVehicleModelTooLongException()
    {
        Assert.Throws<VehicleModelTooLongException>(
            () => new Vehicle(CustomerId, AnyPlate, "Fiat", new string('m', Vehicle.ModelMaxLength + 1), 2010));
    }

    [Fact]
    public void Constructor_WithYearAtTheLimits_IsAccepted()
    {
        Assert.Equal(Vehicle.MinYear, new Vehicle(CustomerId, AnyPlate, "Benz", "Motorwagen", Vehicle.MinYear).Year);
        Assert.Equal(Vehicle.MaxYear, new Vehicle(CustomerId, AnyPlate, "Fiat", "Uno", Vehicle.MaxYear).Year);
    }

    [Fact]
    public void Constructor_WithYearOutOfRange_ThrowsInvalidVehicleYearException()
    {
        Assert.Throws<InvalidVehicleYearException>(
            () => new Vehicle(CustomerId, AnyPlate, "Fiat", "Uno", Vehicle.MinYear - 1));
        Assert.Throws<InvalidVehicleYearException>(
            () => new Vehicle(CustomerId, AnyPlate, "Fiat", "Uno", Vehicle.MaxYear + 1));
    }

    [Fact]
    public void Update_ChangesDetailsAndKeepsIdAndCustomer()
    {
        var vehicle = new Vehicle(CustomerId, AnyPlate, "Fiat", "Uno", 2010);
        var id = vehicle.Id;
        var newPlate = new Plate("XYZ9A87");

        vehicle.Update(newPlate, " VW ", " Gol ", 2015);

        Assert.Equal(id, vehicle.Id);
        Assert.Equal(CustomerId, vehicle.CustomerId);
        Assert.Equal(newPlate, vehicle.LicensePlate);
        Assert.Equal("VW", vehicle.Brand);
        Assert.Equal("Gol", vehicle.Model);
        Assert.Equal(2015, vehicle.Year);
    }

    [Fact]
    public void Update_WithInvalidData_KeepsThePreviousValues()
    {
        var vehicle = new Vehicle(CustomerId, AnyPlate, "Fiat", "Uno", 2010);

        Assert.Throws<EmptyVehicleModelException>(
            () => vehicle.Update(new Plate("XYZ9A87"), "VW", " ", 2015));

        Assert.Equal(AnyPlate, vehicle.LicensePlate);
        Assert.Equal("Fiat", vehicle.Brand);
        Assert.Equal("Uno", vehicle.Model);
        Assert.Equal(2010, vehicle.Year);
    }
}
