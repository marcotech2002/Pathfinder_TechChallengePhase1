using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Domain.ValueObjects;

// Non-negative amount of a part or consumable. The limits match NUMERIC(10,3) in the ERD
public sealed record Quantity
{
    public const decimal MaxValue = 9_999_999.999m;
    public const int DecimalPlaces = 3;

    public static readonly Quantity Zero = new(0m);

    public decimal Value { get; }

    public Quantity(decimal value)
    {
        if (value < 0) throw new NegativeQuantityException();
        if (value > MaxValue) throw new QuantityCeilingException();
        if (decimal.Round(value, DecimalPlaces) != value) throw new InvalidQuantityPrecisionException();

        Value = value;
    }
}
