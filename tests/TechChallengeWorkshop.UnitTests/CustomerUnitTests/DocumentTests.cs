using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.CustomerUnitTests;

public class DocumentTests
{
    [Theory]
    [InlineData("52998224725")]
    [InlineData("529.982.247-25")]
    public void Constructor_WithValidCpf_CreatesDocument(string input)
    {
        var document = new Document(input, DocumentTypeEnum.CPF);

        Assert.Equal("52998224725", document.Number);
        Assert.Equal(DocumentTypeEnum.CPF, document.Type);
        Assert.Equal("529.982.247-25", document.Formatted);
    }

    [Theory]
    [InlineData("11222333000181")]
    [InlineData("11.222.333/0001-81")]
    public void Constructor_WithValidCnpj_CreatesDocument(string input)
    {
        var document = new Document(input, DocumentTypeEnum.CNPJ);

        Assert.Equal("11222333000181", document.Number);
        Assert.Equal(DocumentTypeEnum.CNPJ, document.Type);
        Assert.Equal("11.222.333/0001-81", document.Formatted);
    }

    [Theory]
    [InlineData("52998224724", DocumentTypeEnum.CPF)]
    [InlineData("11111111111", DocumentTypeEnum.CPF)]
    [InlineData("1234567890", DocumentTypeEnum.CPF)]
    [InlineData("abc52998224725", DocumentTypeEnum.CPF)]
    [InlineData("529.982.247 25", DocumentTypeEnum.CPF)]
    [InlineData("５２９９８２２４７２５", DocumentTypeEnum.CPF)]
    [InlineData("11222333000180", DocumentTypeEnum.CNPJ)]
    [InlineData("00000000000000", DocumentTypeEnum.CNPJ)]
    [InlineData("1122233300018", DocumentTypeEnum.CNPJ)]
    [InlineData("abc11222333000181", DocumentTypeEnum.CNPJ)]
    public void Constructor_WithInvalidNumber_ThrowsInvalidDocumentNumberException(
        string number,
        DocumentTypeEnum type)
    {
        var exception = Assert.Throws<InvalidDocumentNumberException>(
            () => new Document(number, type));

        Assert.Equal(number, exception.AttemptedNumber);
        Assert.Equal(type, exception.DocumentType);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithEmptyNumber_ThrowsEmptyDocumentException(string number)
    {
        Assert.Throws<EmptyDocumentException>(
            () => new Document(number, DocumentTypeEnum.CPF));
    }

    [Fact]
    public void Constructor_WithNullNumber_ThrowsEmptyDocumentException()
    {
        Assert.Throws<EmptyDocumentException>(
            () => new Document(null!, DocumentTypeEnum.CPF));
    }

    [Fact]
    public void Constructor_WithUnsupportedType_ThrowsInvalidDocumentTypeException()
    {
        Assert.Throws<InvalidDocumentTypeException>(
            () => new Document("52998224725", (DocumentTypeEnum)0));
    }
}
