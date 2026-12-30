using System.Text.RegularExpressions;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Domain.ValueObjects;

// Brazilian license plate: old format (ABC1234) or Mercosul (ABC1D23).
// The hyphen is accepted on input but never stored, so "ABC-1234" and "abc1234" are the same plate
public sealed record Plate
{
    public const int Length = 7;

    private static readonly Regex PlateRegex = new(
        "^[A-Z]{3}(?:-?[0-9]{4}|[0-9][A-Z][0-9]{2})$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public string Number { get; }

    public Plate(string number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            throw new EmptyPlateException();
        }

        var normalizedNumber = number.Trim().ToUpperInvariant();

        if (!PlateRegex.IsMatch(normalizedNumber))
        {
            throw new InvalidPlateException();
        }

        Number = normalizedNumber.Replace("-", string.Empty);
    }

    public override string ToString() => Number;
}
