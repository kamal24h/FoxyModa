namespace FoxyModa.SharedKernel;

// Amounts are in the specified currency, never in a display unit.
public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        if (currency.Length != 3 || !currency.All(char.IsAsciiLetter))
            throw new ArgumentException("Expected a three-letter currency code.", nameof(currency));
        Currency = currency.ToUpperInvariant();
        if (Currency == "IRR" && decimal.Truncate(amount) != amount)
            throw new ArgumentException("Rials must be whole.", nameof(amount));
        Amount = amount;
    }

    public static Money operator +(Money a, Money b) => new(a.Amount + b.InSameCurrency(a), a.Currency);
    public static Money operator -(Money a, Money b) => new(a.Amount - b.InSameCurrency(a), a.Currency);
    private decimal InSameCurrency(Money other) => Currency == other.Currency
        ? Amount : throw new InvalidOperationException("Explicit currency conversion required.");
    public decimal DisplayTomans() => Currency == "IRR" ? Amount / 10m
        : throw new InvalidOperationException("Only IRR can be displayed in tomans.");
}
