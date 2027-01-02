using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace CourseReg.Modules.Catalog.Domain.ValueObjects;

// Value Object bất biến biểu diễn số tiền VND không âm, làm tròn đến đồng gần nhất theo NFR-11.
public sealed record Money
{
    public const string CurrencyCode = "VND";

    private Money(decimal amountVnd)
    {
        AmountVnd = amountVnd;
    }

    public decimal AmountVnd { get; }

    public static Money Zero { get; } = new(0m);

    public static Money Create(decimal rawAmount) => FromRoundedVnd(rawAmount);

    public static Money FromRoundedVnd(decimal rawAmount)
    {
        if (rawAmount < 0m)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidMoney,
                "Amount in VND cannot be negative.");
        }

        decimal rounded = decimal.Round(rawAmount, 0, MidpointRounding.AwayFromZero);
        return rounded == 0m ? Zero : new Money(rounded);
    }

    public static bool TryCreate(decimal rawAmount, [NotNullWhen(true)] out Money? money)
    {
        if (rawAmount < 0m)
        {
            money = null;
            return false;
        }

        decimal rounded = decimal.Round(rawAmount, 0, MidpointRounding.AwayFromZero);
        money = rounded == 0m ? Zero : new Money(rounded);
        return true;
    }

    public override string ToString() => $"{AmountVnd.ToString("N0", CultureInfo.InvariantCulture)} {CurrencyCode}";
}
