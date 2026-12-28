using System.Globalization;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.InventoryBalanceUnitTests;

public class QuantityTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("0.001")]
    [InlineData("10.5")]
    [InlineData("9999999.999")]
    public void Constructor_WithValidValue_CreatesQuantity(string input)
    {
        var value = decimal.Parse(input, CultureInfo.InvariantCulture);

        Assert.Equal(value, new Quantity(value).Value);
    }

    [Fact]
    public void Constructor_WithNegativeValue_ThrowsNegativeQuantityException() =>
        Assert.Throws<NegativeQuantityException>(() => new Quantity(-0.001m));

    [Fact]
    public void Constructor_AboveTheMaximum_ThrowsQuantityCeilingException() =>
        Assert.Throws<QuantityCeilingException>(() => new Quantity(Quantity.MaxValue + 0.001m));

    [Fact]
    public void Constructor_WithMoreThanThreeDecimalPlaces_ThrowsInvalidQuantityPrecisionException() =>
        Assert.Throws<InvalidQuantityPrecisionException>(() => new Quantity(1.0001m));

    [Fact]
    public void Constructor_WithTrailingZeros_IsAcceptedAndEqual() =>
        Assert.Equal(new Quantity(10m), new Quantity(10.0000m));
}
