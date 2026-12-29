using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.CatalogServiceUnitTests;

public class CatalogServiceTests
{
    private static Money ValidPrice() => new(120.50m);

    [Fact]
    public void Constructor_WithValidData_CreatesCatalogService()
    {
        var service = new CatalogService("  Troca de óleo ", " Inclui filtro ", ValidPrice(), 45);

        Assert.NotEqual(Guid.Empty, service.Id);
        Assert.Equal("Troca de óleo", service.Name);
        Assert.Equal("Inclui filtro", service.Description);
        Assert.Equal(120.50m, service.Price.Amount);
        Assert.Equal(45, service.EstimatedTimeInMinutes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithoutDescription_StoresNull(string? description)
    {
        var service = new CatalogService("Alinhamento", description, ValidPrice(), 30);

        Assert.Null(service.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithEmptyName_ThrowsEmptyCatalogServiceNameException(string? name)
    {
        Assert.Throws<EmptyCatalogServiceNameException>(
            () => new CatalogService(name!, null, ValidPrice(), 30));
    }

    [Fact]
    public void Constructor_WithTextsAtMaximumLength_CreatesCatalogService()
    {
        var name = new string('a', CatalogService.NameMaxLength);
        var description = new string('b', CatalogService.DescriptionMaxLength);

        var service = new CatalogService(name, description, ValidPrice(), 30);

        Assert.Equal(name, service.Name);
        Assert.Equal(description, service.Description);
    }

    [Fact]
    public void Constructor_WithNameTooLong_ThrowsCatalogServiceNameTooLongException()
    {
        var name = new string('a', CatalogService.NameMaxLength + 1);

        Assert.Throws<CatalogServiceNameTooLongException>(
            () => new CatalogService(name, null, ValidPrice(), 30));
    }

    [Fact]
    public void Constructor_WithDescriptionTooLong_ThrowsCatalogServiceDescriptionTooLongException()
    {
        var description = new string('b', CatalogService.DescriptionMaxLength + 1);

        Assert.Throws<CatalogServiceDescriptionTooLongException>(
            () => new CatalogService("Alinhamento", description, ValidPrice(), 30));
    }

    [Fact]
    public void Constructor_WithZeroPrice_ThrowsInvalidCatalogServicePriceException()
    {
        Assert.Throws<InvalidCatalogServicePriceException>(
            () => new CatalogService("Alinhamento", null, new Money(0), 30));
    }

    [Fact]
    public void Constructor_WithNullPrice_ThrowsInvalidCatalogServicePriceException()
    {
        Assert.Throws<InvalidCatalogServicePriceException>(
            () => new CatalogService("Alinhamento", null, null!, 30));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidEstimatedTime_ThrowsInvalidCatalogServiceEstimatedTimeException(int minutes)
    {
        Assert.Throws<InvalidCatalogServiceEstimatedTimeException>(
            () => new CatalogService("Alinhamento", null, ValidPrice(), minutes));
    }

    [Fact]
    public void Constructor_CreatesAnActiveService()
    {
        Assert.True(new CatalogService("Alinhamento", null, ValidPrice(), 30).IsActive);
    }

    [Fact]
    public void Deactivate_RemovesTheServiceFromTheCatalogAndKeepsItsData()
    {
        var service = new CatalogService("Alinhamento", "Dianteiro", ValidPrice(), 30);
        var originalId = service.Id;

        service.Deactivate();

        Assert.False(service.IsActive);
        Assert.Equal(
            (originalId, "Alinhamento", (string?)"Dianteiro", 120.50m, 30),
            (service.Id, service.Name, service.Description, service.Price.Amount, service.EstimatedTimeInMinutes));
    }

    [Fact]
    public void Reactivate_BringsARemovedServiceBackWithTheSameIdAndData()
    {
        var service = new CatalogService("Alinhamento", "Dianteiro", ValidPrice(), 30);
        var originalId = service.Id;
        service.Deactivate();

        service.Reactivate();

        Assert.True(service.IsActive);
        Assert.Equal(
            (originalId, "Alinhamento", (string?)"Dianteiro", 120.50m, 30),
            (service.Id, service.Name, service.Description, service.Price.Amount, service.EstimatedTimeInMinutes));
    }

    [Fact]
    public void Update_WithValidData_ChangesTheDetailsAndKeepsTheId()
    {
        var service = new CatalogService("Alinhamento", "Dianteiro", ValidPrice(), 30);
        var originalId = service.Id;

        service.Update("  Alinhamento 3D ", " Quatro rodas ", new Money(150m), 50);

        Assert.Equal(originalId, service.Id);
        Assert.Equal("Alinhamento 3D", service.Name);
        Assert.Equal("Quatro rodas", service.Description);
        Assert.Equal(150m, service.Price.Amount);
        Assert.Equal(50, service.EstimatedTimeInMinutes);
    }

    [Fact]
    public void Update_WithoutDescription_ClearsIt()
    {
        var service = new CatalogService("Alinhamento", "Dianteiro", ValidPrice(), 30);

        service.Update("Alinhamento", "  ", ValidPrice(), 30);

        Assert.Null(service.Description);
    }

    public static TheoryData<string, string?, decimal, int, Type> InvalidUpdates => new()
    {
        { "  ", null, 150m, 50, typeof(EmptyCatalogServiceNameException) },
        { new string('a', CatalogService.NameMaxLength + 1), null, 150m, 50, typeof(CatalogServiceNameTooLongException) },
        { "Alinhamento 3D", new string('b', CatalogService.DescriptionMaxLength + 1), 150m, 50, typeof(CatalogServiceDescriptionTooLongException) },
        { "Alinhamento 3D", null, 0m, 50, typeof(InvalidCatalogServicePriceException) },
        { "Alinhamento 3D", null, 150m, 0, typeof(InvalidCatalogServiceEstimatedTimeException) }
    };

    // Everything is validated before assigning: a rejected update leaves the service unchanged
    [Theory]
    [MemberData(nameof(InvalidUpdates))]
    public void Update_WithInvalidData_ThrowsAndKeepsTheOriginalDetails(
        string name, string? description, decimal price, int minutes, Type expected)
    {
        var service = new CatalogService("Alinhamento", "Dianteiro", ValidPrice(), 30);

        var exception = Record.Exception(() => service.Update(name, description, new Money(price), minutes));

        Assert.IsType(expected, exception);
        Assert.Equal(
            ("Alinhamento", (string?)"Dianteiro", 120.50m, 30),
            (service.Name, service.Description, service.Price.Amount, service.EstimatedTimeInMinutes));
    }
}
