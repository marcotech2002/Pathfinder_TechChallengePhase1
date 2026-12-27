using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.PartConsumableUnitTests;

public class PartConsumableTests
{
    private static readonly Money AnyPrice = new(35.90m);

    [Theory]
    [InlineData(PartConsumableTypeEnum.Part)]
    [InlineData(PartConsumableTypeEnum.Consumable)]
    public void Constructor_WithValidData_NormalizesTextAndStartsActive(PartConsumableTypeEnum type)
    {
        var item = new PartConsumable("  flt-001 ", "  Filtro de óleo ", " Rosca 3/4 ", type, AnyPrice);

        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal("FLT-001", item.Code);
        Assert.Equal("Filtro de óleo", item.Name);
        Assert.Equal("Rosca 3/4", item.Description);
        Assert.Equal(type, item.Type);
        Assert.Equal(AnyPrice, item.Price);
        Assert.True(item.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithoutCode_ThrowsEmptyPartConsumableCodeException(string? code) =>
        Assert.Throws<EmptyPartConsumableCodeException>(() => NewItem(code: code!));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithoutName_ThrowsEmptyPartConsumableNameException(string? name) =>
        Assert.Throws<EmptyPartConsumableNameException>(() => NewItem(name: name!));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithoutDescription_StoresNull(string? description) =>
        Assert.Null(NewItem(description: description).Description);

    [Fact]
    public void Constructor_WithTextsAtMaxLength_IsAccepted()
    {
        var item = NewItem(
            $" {new string('c', PartConsumable.CodeMaxLength)} ",
            new string('n', PartConsumable.NameMaxLength),
            new string('d', PartConsumable.DescriptionMaxLength));

        Assert.Equal(40, item.Code.Length);
        Assert.Equal(120, item.Name.Length);
        Assert.Equal(500, item.Description!.Length);
    }

    [Fact]
    public void Constructor_WithCodeTooLong_ThrowsPartConsumableCodeTooLongException() =>
        Assert.Throws<PartConsumableCodeTooLongException>(
            () => NewItem(code: new string('c', PartConsumable.CodeMaxLength + 1)));

    [Fact]
    public void Constructor_WithNameTooLong_ThrowsPartConsumableNameTooLongException() =>
        Assert.Throws<PartConsumableNameTooLongException>(
            () => NewItem(name: new string('n', PartConsumable.NameMaxLength + 1)));

    [Fact]
    public void Constructor_WithDescriptionTooLong_ThrowsPartConsumableDescriptionTooLongException() =>
        Assert.Throws<PartConsumableDescriptionTooLongException>(
            () => NewItem(description: new string('d', PartConsumable.DescriptionMaxLength + 1)));

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Constructor_WithUndefinedType_ThrowsInvalidPartConsumableTypeException(int type) =>
        Assert.Throws<InvalidPartConsumableTypeException>(
            () => new PartConsumable("FLT-001", "Filtro", null, (PartConsumableTypeEnum)type, AnyPrice));

    [Fact]
    public void Constructor_WithZeroPrice_IsAccepted() =>
        Assert.Equal(0m, new PartConsumable("FLT-001", "Filtro", null, PartConsumableTypeEnum.Part, new Money(0m)).Price.Amount);

    [Fact]
    public void Constructor_WithoutPrice_ThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(
            () => new PartConsumable("FLT-001", "Filtro", null, PartConsumableTypeEnum.Part, null!));

    [Fact]
    public void Update_ChangesDetailsAndKeepsIdAndStatus()
    {
        var item = NewItem();
        var id = item.Id;
        item.Deactivate();

        item.Update(" ole-5w30 ", " Óleo 5W30 ", null, PartConsumableTypeEnum.Consumable, new Money(49.90m));

        Assert.Equal(id, item.Id);
        Assert.Equal("OLE-5W30", item.Code);
        Assert.Equal("Óleo 5W30", item.Name);
        Assert.Null(item.Description);
        Assert.Equal(PartConsumableTypeEnum.Consumable, item.Type);
        Assert.Equal(new Money(49.90m), item.Price);
        Assert.False(item.IsActive);
    }

    [Fact]
    public void Update_WithInvalidData_KeepsThePreviousValues()
    {
        var item = NewItem(description: "Original");

        // The type is the last rule checked, so every other field was already accepted
        Assert.Throws<InvalidPartConsumableTypeException>(
            () => item.Update("NOVO", "Novo", "Nova", (PartConsumableTypeEnum)99, new Money(1m)));

        Assert.Equal("FLT-001", item.Code);
        Assert.Equal("Filtro de óleo", item.Name);
        Assert.Equal("Original", item.Description);
        Assert.Equal(PartConsumableTypeEnum.Part, item.Type);
        Assert.Equal(AnyPrice, item.Price);
    }

    [Fact]
    public void EnsureActive_WithActiveItem_DoesNotThrow() => NewItem().EnsureActive();

    [Fact]
    public void EnsureActive_AfterDeactivation_ThrowsInactivePartConsumableException()
    {
        var item = NewItem();

        item.Deactivate();

        Assert.False(item.IsActive);
        Assert.Throws<InactivePartConsumableException>(item.EnsureActive);
    }

    private static PartConsumable NewItem(
        string code = "FLT-001",
        string name = "Filtro de óleo",
        string? description = null) =>
        new(code, name, description, PartConsumableTypeEnum.Part, AnyPrice);
}
