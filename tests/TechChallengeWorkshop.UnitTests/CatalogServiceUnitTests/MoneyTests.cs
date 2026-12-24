using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.CatalogServiceUnitTests;

public class MoneyTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("0.01")]
    [InlineData("120.50")]
    [InlineData("120.500")]
    [InlineData("9999999999.99")]
    public void Constructor_WithValidAmount_CreatesMoney(string input)
    {
        var amount = decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(amount, new Money(amount).Amount);
    }

    [Fact]
    public void Constructor_WithNegativeAmount_ThrowsNegativeMoneyException()
    {
        Assert.Throws<NegativeMoneyException>(() => new Money(-0.01m));
    }

    [Fact]
    public void Constructor_AboveMaxAmount_ThrowsPriceCeilingException()
    {
        Assert.Throws<PriceCeilingException>(() => new Money(Money.MaxAmount + 0.01m));
    }

    [Fact]
    public void Constructor_WithMoreThanTwoDecimalPlaces_ThrowsInvalidMoneyPrecisionException()
    {
        Assert.Throws<InvalidMoneyPrecisionException>(() => new Money(10.999m));
    }

    [Fact]
    public void Equality_WithSameAmount_IsEqual()
    {
        Assert.Equal(new Money(10m), new Money(10.00m));
    }
}
