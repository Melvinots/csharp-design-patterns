using System.Globalization;
using Interpreter.Rules;

namespace Interpreter.Parsing;

/// <summary>
/// Turns text into a tree of rules. There is one method for each line of the grammar:
/// <code>
/// rule       = both { "or" both }
/// both       = comparison { "and" comparison }
/// comparison = "total" ">" number | "country" "=" two letters
/// </code>
/// </summary>
public sealed class RuleParser
{
    private readonly string[] _words;
    private int _position;

    private RuleParser(string text)
        => _words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    /// <exception cref="FormatException">The text is not a valid rule. The message says why.</exception>
    public static IRule Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var parser = new RuleParser(text);
        var rule = parser.ParseRule();

        return parser._position == parser._words.Length
            ? rule
            : throw parser.Expected("'and', 'or' or the end of the rule");
    }

    private IRule ParseRule()
    {
        var rule = ParseBoth();

        while (TryRead("or"))
            rule = new EitherRule(rule, ParseBoth());

        return rule;
    }

    // Called by ParseRule for each side of an "or". That is why "and" is stronger than "or".
    private IRule ParseBoth()
    {
        var rule = ParseComparison();

        while (TryRead("and"))
            rule = new BothRules(rule, ParseComparison());

        return rule;
    }

    private IRule ParseComparison()
    {
        if (TryRead("total"))
        {
            Read(">");
            return new TotalAbove(ReadAmount());
        }

        if (TryRead("country"))
        {
            Read("=");
            return new CountryIs(ReadCountry());
        }

        throw Expected("'total' or 'country'");
    }

    // ---------- Reading single words

    private string? CurrentWord => _position < _words.Length ? _words[_position] : null;

    private bool TryRead(string word)
    {
        if (!string.Equals(CurrentWord, word, StringComparison.OrdinalIgnoreCase))
            return false;

        _position++;
        return true;
    }

    private void Read(string word)
    {
        if (!TryRead(word))
            throw Expected($"'{word}'");
    }

    private decimal ReadAmount()
    {
        if (!decimal.TryParse(CurrentWord, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
            throw Expected("an amount such as 1000 or 99.50");

        _position++;
        return amount;
    }

    private string ReadCountry()
    {
        if (CurrentWord is not { Length: 2 } country || !country.All(char.IsAsciiLetter))
            throw Expected("a country of two letters");

        _position++;
        return country.ToUpperInvariant();
    }

    private FormatException Expected(string expected)
        => new($"Word {_position + 1}: expected {expected}, but found {(CurrentWord is null ? "the end" : $"'{CurrentWord}'")}.");
}
