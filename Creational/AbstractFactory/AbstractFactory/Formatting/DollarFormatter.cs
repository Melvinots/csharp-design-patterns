using System.Globalization;
using AbstractFactory.Interfaces;

namespace AbstractFactory.Formatting;

/// <summary>A Concrete Product: $1,190.00</summary>
public sealed class DollarFormatter : IPriceFormatter
{
    public string Format(decimal amount) => "$" + amount.ToString("N2", CultureInfo.InvariantCulture);
}
