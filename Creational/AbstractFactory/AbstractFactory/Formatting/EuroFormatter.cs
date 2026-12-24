using System.Globalization;
using AbstractFactory.Interfaces;

namespace AbstractFactory.Formatting;

/// <summary>A Concrete Product: 1.190,00 €</summary>
public sealed class EuroFormatter : IPriceFormatter
{
    // Written out here, so the result does not depend on the cultures installed on the server.
    private static readonly NumberFormatInfo GermanNumbers = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = "."
    };

    public string Format(decimal amount) => amount.ToString("N2", GermanNumbers) + " €";
}
