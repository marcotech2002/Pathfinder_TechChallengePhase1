using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.VehicleUnitTests;

public class PlateTests
{
    [Theory]
    [InlineData("ABC1234", "ABC1234")]   // old format
    [InlineData("ABC1D23", "ABC1D23")]   // Mercosul
    [InlineData("ABC-1234", "ABC1234")]  // hyphen is removed
    [InlineData("abc1d23", "ABC1D23")]   // lower case is upper-cased
    [InlineData("  abc1234  ", "ABC1234")]
    public void Constructor_WithValidPlate_StoresTheNormalizedNumber(string input, string expected)
    {
        var plate = new Plate(input);

        Assert.Equal(expected, plate.Number);
        Assert.Equal(Plate.Length, plate.Number.Length);
    }

    [Fact]
    public void Plates_WrittenDifferently_AreEqualAfterNormalization()
    {
        Assert.Equal(new Plate("ABC-1234"), new Plate("abc1234"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithoutNumber_ThrowsEmptyPlateException(string? input)
    {
        Assert.Throws<EmptyPlateException>(() => new Plate(input!));
    }

    [Theory]
    [InlineData("AB1234")]     // two letters
    [InlineData("ABCD123")]    // four letters
    [InlineData("ABC12345")]   // too long
    [InlineData("ABC 1234")]   // space as separator
    [InlineData("ABC--1234")]  // double hyphen
    [InlineData("1BC1234")]    // starts with a digit
    [InlineData("ABC1DD3")]    // Mercosul with two letters
    [InlineData("ABC-1D23")]   // hyphen is not valid in the Mercosul format
    public void Constructor_WithInvalidFormat_ThrowsInvalidPlateException(string input)
    {
        Assert.Throws<InvalidPlateException>(() => new Plate(input));
    }
}
