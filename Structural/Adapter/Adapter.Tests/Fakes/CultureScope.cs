using System.Globalization;

namespace Adapter.Tests.Fakes
{
    /// <summary>
    /// Temporarily switches the current culture. <see cref="CommaDecimal"/> mimics locales such as
    /// de-DE or pt-BR without depending on the machine having that culture's data installed.
    /// </summary>
    public sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _original = CultureInfo.CurrentCulture;

        public CultureScope(CultureInfo culture) => CultureInfo.CurrentCulture = culture;

        public static CultureInfo CommaDecimal()
        {
            var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.NumberFormat.NumberDecimalSeparator = ",";
            culture.NumberFormat.NumberGroupSeparator = ".";
            return culture;
        }

        public void Dispose() => CultureInfo.CurrentCulture = _original;
    }
}
