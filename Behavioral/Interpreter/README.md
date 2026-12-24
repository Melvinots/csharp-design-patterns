# Interpreter Pattern

> A C# / .NET example of discount rules written as text, such as `total > 1000 and country = PH`: the text is turned into a tree of small rule objects, and the tree decides which carts get the discount.

## 1. Intent

Define a **small language**, and represent each part of a sentence in it as an **object** that knows what it means.

It works like reading sheet music. There are only a few symbols, each with a clear meaning. Together they describe any song, and the musician does not need new training for each one.

> **Note:** The classic pattern describes only the **objects** and how they are evaluated. Turning text into these objects is called *parsing*, and the pattern does not say how to do it. This project contains both, because a language without a reader is not very useful. The rule objects are in `Rules/`, and the parser is in `Parsing/`.

## 2. Problem

A shop has a rule for its discount, written in code:

```csharp
public bool GetsDiscount(Cart cart)
    => cart.Total > 1000 && cart.Country == "PH";
```

The marketing team changes it every week. The next idea is a settings page with fixed fields:

```csharp
public bool GetsDiscount(Cart cart, DiscountSettings settings)
    => (settings.MinTotal == null || cart.Total > settings.MinTotal)
    && (settings.Country == null || cart.Country == settings.Country);
```

- **In code:** each new rule needs a developer and a new version of the program.
- **With fixed fields:** only the combinations somebody thought of are possible. "Above 5000, **or** above 1000 in the Philippines" does not fit.

| Change request | Without a rule language |
|---|---|
| Change 1000 to 1500 | A new release, or a settings field |
| Combine two conditions with "or" | New code |
| A different rule for each campaign | Another method each time |

## 3. Real-World Scenario

An online store saves its discount rules as text. The language is very small:

| Part | Example | Meaning |
|---|---|---|
| `total > number` | `total > 99.50` | The cart is worth more than this amount |
| `country = XX` | `country = PH` | The cart is sent to this country |
| `and` | `total > 1000 and country = PH` | Both sides must be true |
| `or` | `total > 5000 or country = PH` | At least one side must be true |

As in mathematics, where × comes before +, **`and` comes before `or`**.

The **grammar** says the same in a precise form. `{ ... }` means "any number of times":

```text
rule       = both { "or" both }
both       = comparison { "and" comparison }
comparison = "total" ">" number | "country" "=" two letters
```

## 4. Implementation

**The rule objects.** One small class for each part of the language:

```csharp
public interface IRule
{
    bool IsMetBy(Cart cart);
}

public sealed record TotalAbove(decimal Amount) : IRule             // a leaf
{
    public bool IsMetBy(Cart cart) => cart.Total > Amount;
}

public sealed record BothRules(IRule Left, IRule Right) : IRule     // contains other rules
{
    public bool IsMetBy(Cart cart) => Left.IsMetBy(cart) && Right.IsMetBy(cart);
}
```

(Each one also has a `ToString` that shows the rule as text.)

**The parser.** One method for each line of the grammar:

```csharp
private IRule ParseRule()                        // rule = both { "or" both }
{
    var rule = ParseBoth();

    while (TryRead("or"))
        rule = new EitherRule(rule, ParseBoth());

    return rule;
}

private IRule ParseBoth()                        // both = comparison { "and" comparison }
{
    var rule = ParseComparison();

    while (TryRead("and"))
        rule = new BothRules(rule, ParseComparison());

    return rule;
}
```

**Using it:**

```csharp
IRule rule = RuleParser.Parse("total > 1000 and country = PH");      // once

bool discount = rule.IsMetBy(new Cart(Total: 1500m, Country: "PH")); // as often as you like
```

### Project Structure

```text
Interpreter/
├── Interpreter/                       # console app
│   ├── Rules/           Cart, IRule, TotalAbove, CountryIs, BothRules, EitherRule
│   ├── Parsing/         RuleParser
│   └── Program.cs
├── Interpreter.Tests/                 # xUnit tests, hand-written fakes (no mocking library)
│   ├── Rules/           RuleTests
│   ├── Parsing/         RuleParserTests
│   └── Fakes/           FakeRule, CultureScope
└── README.md
```

`Rules/` never refers to `Parsing/`. `Interpreter` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/Interpreter/Interpreter
dotnet test Behavioral/Interpreter/Interpreter.Tests
```

The demo waits for **Enter** at the end. It checks three carts against two rules, and shows what happens with mistakes. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════════╗
║  Interpreter Pattern: Discount Rules as Text  ║
╚═══════════════════════════════════════════════╝

▶ total > 1000 and country = PH
────────────────────────────────────────
  Understood as   : (total > 1000 and country = PH)
  Total    Country  Discount
  ----------------------------
  1500.00  PH       Yes
  1500.00  DE       No
  6000.00  DE       No

▶ total > 5000 or total > 1000 and country = PH
────────────────────────────────────────
  Understood as   : (total > 5000 or (total > 1000 and country = PH))
  Total    Country  Discount
  ----------------------------
  1500.00  PH       Yes
  1500.00  DE       No
  6000.00  DE       Yes

▶ Mistakes in a rule
────────────────────────────────────────
  ✘  total > lots  ->  Word 3: expected an amount such as 1000 or 99.50, but found 'lots'.
  ✘  total > 1000 and  ->  Word 5: expected 'total' or 'country', but found the end.
  ✘  weight > 5  ->  Word 1: expected 'total' or 'country', but found 'weight'.

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class IRule {
        <<interface>>
        +IsMetBy(cart) bool
    }
    class TotalAbove {
        +Amount decimal
    }
    class CountryIs {
        +Country string
    }
    class BothRules {
        +Left IRule
        +Right IRule
    }
    class EitherRule {
        +Left IRule
        +Right IRule
    }
    class Cart {
        +Total decimal
        +Country string
    }
    class RuleParser {
        +Parse(text)$ IRule
    }

    IRule <|.. TotalAbove
    IRule <|.. CountryIs
    IRule <|.. BothRules
    IRule <|.. EitherRule
    BothRules o-- IRule : left and right
    EitherRule o-- IRule : left and right
    IRule ..> Cart : checks
    RuleParser ..> IRule : creates
```

| Participant | Responsibility |
|---|---|
| `IRule` (abstract expression) | Every part of the language can be checked against a cart. |
| `TotalAbove`, `CountryIs` (terminal expressions) | The leaves of the tree. They look at the cart. |
| `BothRules`, `EitherRule` (nonterminal expressions) | Combine the answers of two other rules. |
| `Cart` (context) | The facts that rules are checked against. |
| `RuleParser` | Builds the tree from text. Not part of the classic pattern. |
| `Program` (client) | Parses a rule once and checks many carts. |

**The tree** for `total > 5000 or total > 1000 and country = PH`

```mermaid
flowchart TD
    Or["EitherRule (or)"] --> A["TotalAbove 5000"]
    Or --> And["BothRules (and)"]
    And --> B["TotalAbove 1000"]
    And --> C["CountryIs PH"]
```

**Flow** (a cart of 1500 from PH)

```mermaid
sequenceDiagram
    participant Program
    participant Or as EitherRule
    participant A as TotalAbove 5000
    participant And as BothRules
    participant B as TotalAbove 1000
    participant C as CountryIs PH

    Program->>Or: IsMetBy(cart)
    Or->>A: IsMetBy(cart)
    A-->>Or: false
    Or->>And: IsMetBy(cart)
    And->>B: IsMetBy(cart)
    B-->>And: true
    And->>C: IsMetBy(cart)
    C-->>And: true
    And-->>Or: true
    Or-->>Program: true
```

**Design choices worth noting**

- **This is a Composite with a meaning.** Leaves and combined rules share one interface, so a rule can contain rules of any depth.
- **"`and` before `or`" is not written in an `if`.** It comes from the order of the calls: `ParseRule` asks `ParseBoth` for each side, so every `and` group is finished before the `or` sees it.
- **Text is read once.** After that, only objects are used. Mistakes are found when the rule is saved, not when a customer pays.
- **Error messages say where, what was expected and what was found.** The authors of the rules are not developers.
- **The rules are records.** Two trees with the same content are equal, so a parser test can compare whole trees in one line.
- **Rules cannot run code.** The language can only do what the grammar allows. That is much safer than running C# from a text field.

**Testing** uses xUnit with hand-written fakes. 35 test cases (each `[InlineData]` row counts). The tests were also checked by putting 24 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Rules, without text | Exact limits, upper and lower case, every combination of true and false, the cart is passed on |
| Parser | `and` before `or` on both sides, long chains, extra spaces, amounts in every culture |
| Mistakes | Eleven invalid texts with their exact message |
| Together | A rule from text checks four carts |

## 6. When to Use It

- There is a **small and stable language**, such as filters, rules or formulas.
- **Users** write or change the sentences while the program is running.
- The same sentence is checked **many times** with different data.

Typical examples: search filters, discount and alert rules, formulas in spreadsheets, regular expressions.

Skip it when:

- The rules **rarely change**. Write them in C#.
- A few **fixed settings** are enough.
- The language is **large**. Use a parser library, or a language that already exists.

**Common pitfalls**

1. **A language that keeps growing** until it is a bad programming language. Stop early.
2. **Checking text again for each use** instead of keeping the tree.
3. **Poor error messages**, such as "invalid rule".
4. **Forgetting the end of the text:** `total > 5 country = PH` must be an error, and not silently mean `total > 5`.
5. **Numbers that depend on the server's culture**: `99.50` or `99,50`.

## 7. Pros and Cons

**Pros**

- **New rules without a new release.**
- **Each part of the language is a tiny class.**
- **Easy to extend a little:** a new comparison is one class and a few lines in the parser.
- **Safe:** only what the grammar allows is possible.

**Cons**

- **One class per grammar rule.** Large languages become hard to manage.
- Users must learn the language.
- Writing a good parser is more work than the pattern itself.

**Known limits**

- **No brackets, no `not`, no `<`.** Adding brackets is a good exercise: only `ParseComparison` has to change.
- **Spaces are required:** `total>1000` is an error.
- **Any two letters are accepted as a country**, also `XX`.
- **A rule only says yes or no.** The size of the discount is not part of the language.

## 8. Alternatives

| Approach | Difference |
|---|---|
| C# code or settings | Best for rules that rarely change. |
| Composite | The same tree structure. Interpreter gives it the meaning of a **language**. |
| Strategy | Exchanges one whole algorithm, written by a developer. Here, users combine small parts themselves. |
| Visitor | Useful together: if the tree needs many operations (check, print, explain), each one can be a visitor. |
| Specification pattern | The same rule objects, but combined in **C#** instead of text: `new BothRules(new TotalAbove(1000), new CountryIs("PH"))`. |
| Parser libraries (Sprache, Superpower, ANTLR) | Better for larger languages. |

**You already use languages like this:** LINQ to a database builds an expression tree from your C# code, and EF Core translates that tree into SQL. Regular expressions are a small language too.

## 9. Key Takeaways

- One class for each **part of the language**, all with the same interface.
- Sentences become a **tree**. Checking it means asking the top, which asks its parts.
- **Parsing** (text to tree) and **interpreting** (asking the tree) are two separate jobs.
- One parser method per grammar line. Their **order** decides what is stronger.
- Keep the language **small**.
- It is rarely needed, but it explains how filters, formulas and query languages work.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Wikipedia: Interpreter pattern](https://en.wikipedia.org/wiki/Interpreter_pattern)
- [Wikipedia: Recursive descent parser](https://en.wikipedia.org/wiki/Recursive_descent_parser)
- [Microsoft Learn: Expression trees](https://learn.microsoft.com/dotnet/csharp/advanced-topics/expression-trees/)
