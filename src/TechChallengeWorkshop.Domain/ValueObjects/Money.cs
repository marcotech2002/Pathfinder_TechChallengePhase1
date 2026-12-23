using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Domain.ValueObjects;

// Non-negative amount in Brazilian reais (BRL), the only currency in the MVP
public sealed record Money
{
    public decimal Amount { get; }

    public Money(decimal amount)
    {
        if (amount < 0) throw new NegativeMoneyException();
        if (amount > 999999999999.99m) throw new PriceCeilingException();
        if (decimal.Round(amount, 2) != amount) throw new InvalidMoneyPrecisionException();

        Amount = amount;
    }
}
