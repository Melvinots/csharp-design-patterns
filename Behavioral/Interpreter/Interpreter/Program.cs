using System.Globalization;
using Interpreter.Parsing;
using Interpreter.Rules;
using Shared;

DemoConsole.Title("Interpreter Pattern: Discount Rules as Text");

Cart[] carts =
[
    new(Total: 1500m, Country: "PH"),
    new(Total: 1500m, Country: "DE"),
    new(Total: 6000m, Country: "DE")
];

// These texts could come from a database or a settings page.
ShowRule("total > 1000 and country = PH");
ShowRule("total > 5000 or total > 1000 and country = PH");

DemoConsole.Section("Mistakes in a rule");

ShowMistake("total > lots");
ShowMistake("total > 1000 and");
ShowMistake("weight > 5");

DemoConsole.WaitForExit();

void ShowRule(string text)
{
    // Reading the text happens once. The finished tree can check any number of carts.
    var rule = RuleParser.Parse(text);

    DemoConsole.Section(text);
    DemoConsole.Info("Understood as", rule);

    DemoConsole.Table(
        ["Total", "Country", "Discount"],
        carts.Select(cart => new[]
        {
            cart.Total.ToString("F2", CultureInfo.InvariantCulture),
            cart.Country,
            rule.IsMetBy(cart) ? "Yes" : "No"
        }));
}

static void ShowMistake(string text)
{
    try
    {
        RuleParser.Parse(text);
    }
    catch (FormatException exception)
    {
        DemoConsole.Failure($"{text}  ->  {exception.Message}");
    }
}
