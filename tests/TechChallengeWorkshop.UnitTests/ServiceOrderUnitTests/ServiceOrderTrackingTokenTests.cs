using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.ServiceOrderUnitTests;

public class ServiceOrderTrackingTokenTests
{
    private const string FirstHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string SecondHash = "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";

    private readonly ServiceOrder _serviceOrder;

    public ServiceOrderTrackingTokenTests()
    {
        var customerId = Guid.NewGuid();
        var vehicle = new Vehicle(customerId, new Plate("ABC1234"), "Fiat", "Uno", 2010);
        _serviceOrder = new ServiceOrder(customerId, vehicle, Guid.NewGuid());
    }

    [Fact]
    public void NewServiceOrder_HasNoTrackingTokenUntilOneIsAssigned() =>
        Assert.Null(_serviceOrder.TrackingTokenHash);

    [Fact]
    public void AssignTrackingToken_WithSha256Hash_StoresIt()
    {
        _serviceOrder.AssignTrackingToken(FirstHash);

        Assert.Equal(FirstHash, _serviceOrder.TrackingTokenHash);
        Assert.Equal(ServiceOrder.TrackingTokenHashLength, _serviceOrder.TrackingTokenHash!.Length);
    }

    [Fact]
    public void AssignTrackingToken_Again_ReplacesThePreviousToken()
    {
        _serviceOrder.AssignTrackingToken(FirstHash);

        _serviceOrder.AssignTrackingToken(SecondHash);

        Assert.Equal(SecondHash, _serviceOrder.TrackingTokenHash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    // A raw Base64Url token, as the customer receives it: it must never be stored
    [InlineData("q8Xh3k2-Vb_9mZt0LpQwErTyUiOpAsDfGhJkLzXcVbN")]
    // Uppercase hexadecimal: hashes are always stored in lowercase, so lookups compare the same text
    [InlineData("0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF")]
    // One character short and one character over
    [InlineData("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcde")]
    [InlineData("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef0")]
    // Not hexadecimal
    [InlineData("g123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef")]
    public void AssignTrackingToken_WithAnythingButALowercaseSha256Hash_ThrowsAndKeepsThePreviousToken(string? tokenHash)
    {
        _serviceOrder.AssignTrackingToken(FirstHash);

        Assert.Throws<InvalidTrackingTokenHashException>(() => _serviceOrder.AssignTrackingToken(tokenHash!));
        Assert.Equal(FirstHash, _serviceOrder.TrackingTokenHash);
    }
}
