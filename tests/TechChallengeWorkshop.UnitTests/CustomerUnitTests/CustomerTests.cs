using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.CustomerUnitTests;

public class CustomerTests
{
    private static Document ValidDocument() =>
        new("529.982.247-25", DocumentTypeEnum.CPF);

    [Fact]
    public void Constructor_WithValidData_CreatesCustomerAndNormalizesPhone()
    {
        var beforeCreation = DateTime.UtcNow;

        var customer = new Customer(
            "Jason",
            ValidDocument(),
            "+55 (16) 98765-4321",
            "jason@example.com");

        var afterCreation = DateTime.UtcNow;

        Assert.Equal("Jason", customer.Name);
        Assert.Equal("52998224725", customer.Document.Number);
        Assert.Equal(DocumentTypeEnum.CPF, customer.Document.Type);
        Assert.Equal("+5516987654321", customer.Phone);
        Assert.Equal("jason@example.com", customer.Email);
        Assert.InRange(customer.RegistrationDate, beforeCreation, afterCreation);
        Assert.Equal(DateTimeKind.Utc, customer.RegistrationDate.Kind);
    }

    [Fact]
    public void VehiclesCollection_CannotBeModifiedByConsumers()
    {
        var customer = new Customer(
            "Jason",
            ValidDocument(),
            "+5516987654321",
            "jason@example.com");

        Assert.Throws<NotSupportedException>(
            () => ((ICollection<Vehicle>)customer.Vehicles).Add(null!));
        Assert.Empty(customer.Vehicles);
    }

    [Fact]
    public void Constructor_WithBrazilianMobileNumber_StoresNormalizedE164Phone()
    {
        var customer = new Customer(
            "Jason",
            ValidDocument(),
            "+55 (16) 99992-1156",
            "jason@example.com");

        Assert.Equal("+5516999921156", customer.Phone);
        Assert.Equal(14, customer.Phone.Length);
    }

    [Fact]
    public void Constructor_WithInternationalNumber_StoresCountryCallingCode()
    {
        var customer = new Customer(
            "Jason",
            ValidDocument(),
            "+1 (202) 555-0123",
            "jason@example.com");

        Assert.Equal("+12025550123", customer.Phone);
    }

    [Fact]
    public void UpdateDetails_ChangesEditableDataAndPreservesIdAndRegistrationDate()
    {
        var customer = new Customer(
            "Jason",
            ValidDocument(),
            "+5516987654321",
            "jason@example.com");
        var id = customer.Id;
        var registrationDate = customer.RegistrationDate;

        customer.UpdateDetails(
            "Ana",
            new Document("11144477735", DocumentTypeEnum.CPF),
            "+5511999999999",
            "ana@example.com");

        Assert.Equal(id, customer.Id);
        Assert.Equal(registrationDate, customer.RegistrationDate);
        Assert.Equal("Ana", customer.Name);
        Assert.Equal("11144477735", customer.Document.Number);
        Assert.Equal("+5511999999999", customer.Phone);
        Assert.Equal("ana@example.com", customer.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithEmptyName_ThrowsEmptyCustomerNameException(string? name)
    {
        Assert.Throws<EmptyCustomerNameException>(
            () => new Customer(name!, ValidDocument(), "+5516987654321", "jason@example.com"));
    }

    [Fact]
    public void Constructor_WithNullDocument_ThrowsNullCustomerDocumentException()
    {
        Assert.Throws<NullCustomerDocumentException>(
            () => new Customer("Jason", null!, "+5516987654321", "jason@example.com"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithEmptyPhone_ThrowsEmptyCustomerPhoneException(string? phone)
    {
        Assert.Throws<EmptyCustomerPhoneException>(
            () => new Customer("Jason", ValidDocument(), phone!, "jason@example.com"));
    }

    [Theory]
    [InlineData("123456")]
    [InlineData("01234567")]
    [InlineData("1234567890123456")]
    [InlineData("+55ABC16987654321")]
    [InlineData("+5516+987654321")]
    [InlineData("(16) 99992-1156")]
    [InlineData("55 (16) 99992-1156")]
    [InlineData("+1234567")]
    [InlineData("+0 (16) 99992-1156")]
    public void Constructor_WithInvalidPhone_ThrowsInvalidCustomerPhoneException(string phone)
    {
        Assert.Throws<InvalidCustomerPhoneException>(
            () => new Customer("Jason", ValidDocument(), phone, "jason@example.com"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithEmptyEmail_ThrowsEmptyCustomerEmailException(string? email)
    {
        Assert.Throws<EmptyCustomerEmailException>(
            () => new Customer("Jason", ValidDocument(), "+5516987654321", email!));
    }

    [Theory]
    [InlineData("invalid-email")]
    [InlineData("name@localhost")]
    [InlineData("name @example.com")]
    public void Constructor_WithInvalidEmail_ThrowsInvalidCustomerEmailException(string email)
    {
        Assert.Throws<InvalidCustomerEmailException>(
            () => new Customer("Jason", ValidDocument(), "+5516987654321", email));
    }
}
