using System.Globalization;

namespace AbstractFactory.Tests.Fakes;

/// <summary>Switches the current culture for one test and restores it afterwards.</summary>
public sealed class CultureScope : IDisposable
{
    private readonly CultureInfo _original = CultureInfo.CurrentCulture;

    public CultureScope(CultureInfo culture)
    {
        CultureInfo.CurrentCulture = culture;
    }

    /// <summary>A culture that writes 1250,50 instead of 1250.50 (like de-DE or fr-FR), without needing ICU data.</summary>
    public static CultureScope CommaDecimal()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NumberDecimalSeparator = ",";

        return new CultureScope(culture);
    }

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _original;
    }
}
