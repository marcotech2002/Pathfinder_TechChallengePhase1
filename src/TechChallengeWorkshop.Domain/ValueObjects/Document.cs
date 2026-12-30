using System.Text.RegularExpressions;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Domain.ValueObjects;

public sealed partial record Document
{
    public string Number { get; }
    public DocumentTypeEnum Type { get; }

    public Document(string number, DocumentTypeEnum type)
    {
        if (string.IsNullOrWhiteSpace(number))
            throw new EmptyDocumentException();

        var hasValidInputFormat = type switch
        {
            DocumentTypeEnum.CPF => CpfInputFormatRegex().IsMatch(number),
            DocumentTypeEnum.CNPJ => CnpjInputFormatRegex().IsMatch(number),
            _ => throw new InvalidDocumentTypeException(type)
        };

        if (!hasValidInputFormat)
            throw new InvalidDocumentNumberException(number, type);

        var digitsOnly = NonDigitsRegex().Replace(number, string.Empty);

        var isValid = type switch
        {
            DocumentTypeEnum.CPF => IsValidCpf(digitsOnly),
            DocumentTypeEnum.CNPJ => IsValidCnpj(digitsOnly),
            _ => throw new InvalidDocumentTypeException(type)
        };

        if (!isValid)
            throw new InvalidDocumentNumberException(number, type);

        Number = digitsOnly;
        Type = type;
    }

    public string Formatted => Type switch
    {
        DocumentTypeEnum.CPF => Convert.ToUInt64(Number).ToString(@"000\.000\.000\-00"),
        DocumentTypeEnum.CNPJ => Convert.ToUInt64(Number).ToString(@"00\.000\.000\/0000\-00"),
        _ => Number
    };

    private static bool IsValidCpf(string cpf)
    {
        if (!CpfFormatRegex().IsMatch(cpf) || AllDigitsEqualRegex().IsMatch(cpf))
            return false;

        int[] mult1 = [10, 9, 8, 7, 6, 5, 4, 3, 2];
        int[] mult2 = [11, 10, 9, 8, 7, 6, 5, 4, 3, 2];

        var temp = cpf[..9];
        var sum = mult1.Select((m, i) => (temp[i] - '0') * m).Sum();
        var remainder = sum % 11;
        var digit1 = remainder < 2 ? 0 : 11 - remainder;

        temp += digit1;
        sum = mult2.Select((m, i) => (temp[i] - '0') * m).Sum();
        remainder = sum % 11;
        var digit2 = remainder < 2 ? 0 : 11 - remainder;

        return cpf.EndsWith($"{digit1}{digit2}");
    }

    private static bool IsValidCnpj(string cnpj)
    {
        if (!CnpjFormatRegex().IsMatch(cnpj) || AllDigitsEqualRegex().IsMatch(cnpj))
            return false;

        int[] mult1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int[] mult2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

        var temp = cnpj[..12];
        var sum = mult1.Select((m, i) => (temp[i] - '0') * m).Sum();
        var remainder = sum % 11;
        var digit1 = remainder < 2 ? 0 : 11 - remainder;

        temp += digit1;
        sum = mult2.Select((m, i) => (temp[i] - '0') * m).Sum();
        remainder = sum % 11;
        var digit2 = remainder < 2 ? 0 : 11 - remainder;

        return cnpj.EndsWith($"{digit1}{digit2}");
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigitsRegex();

    [GeneratedRegex(@"^[0-9]{11}$")]
    private static partial Regex CpfFormatRegex();

    [GeneratedRegex(@"^(?:[0-9]{11}|[0-9]{3}\.[0-9]{3}\.[0-9]{3}-[0-9]{2})$")]
    private static partial Regex CpfInputFormatRegex();

    [GeneratedRegex(@"^[0-9]{14}$")]
    private static partial Regex CnpjFormatRegex();

    [GeneratedRegex(@"^(?:[0-9]{14}|[0-9]{2}\.[0-9]{3}\.[0-9]{3}/[0-9]{4}-[0-9]{2})$")]
    private static partial Regex CnpjInputFormatRegex();

    [GeneratedRegex(@"^(\d)\1+$")]
    private static partial Regex AllDigitsEqualRegex();
}
