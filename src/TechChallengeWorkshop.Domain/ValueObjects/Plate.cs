using System.Text.RegularExpressions;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Domain.ValueObjects;

public sealed partial record Plate
{
    private static readonly Regex PlateRegex =
        new(
            @"^[A-Z]{3}-?[0-9][A-Z0-9][0-9]{2}$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public string Number { get; }

    public Plate(string number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            throw new EmptyPlateException();
        }

        var normalizedNumber = number
            .Trim()
            .ToUpperInvariant();

        if (!PlateRegex.IsMatch(normalizedNumber))
        {
            throw new InvalidPlateException();
        }

        Number = normalizedNumber;
    }

    public override string ToString() => Number;
}