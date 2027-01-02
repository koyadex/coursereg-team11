using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace CourseReg.Modules.Catalog.Domain.ValueObjects;

// Value Object bất biến biểu diễn số tín chỉ dương của học phần (> 0) trong module Catalog.
public sealed record Credits
{
    private Credits(int value)
    {
        Value = value;
    }

    public int Value { get; }

    public static Credits Create(int value)
    {
        if (value <= 0)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidCredits,
                "Course credits must be greater than zero.");
        }

        return new Credits(value);
    }

    public static bool TryCreate(int value, [NotNullWhen(true)] out Credits? credits)
    {
        if (value <= 0)
        {
            credits = null;
            return false;
        }

        credits = new Credits(value);
        return true;
    }

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
