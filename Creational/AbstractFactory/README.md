# Abstract Factory Pattern

> A C# / .NET example of one checkout that works in several countries: each market has a factory that creates the tax rule and the price format together, so the two always match.

## 1. Intent

Create **families of related objects** through one interface, without the client knowing the concrete classes.

The important word is *families*. The objects are meant to be used together, and mixing objects from different families is a bug.

> **Note:** Here the abstract factory is `IMarketFactory`. A family is "everything checkout needs for one market": an `ITaxPolicy` and an `IPriceFormatter`. The tax rates are real standard rates, but the rules are **simplified** for the demo and are not tax advice.

## 2. Problem

A shop sells in the Philippines and Germany, and is about to open in the United States. Checkout picks each object separately:

```csharp
ITaxPolicy taxPolicy = country switch
{
    "PH" => new VatIncludedTaxPolicy(0.12m),
    "DE" => new VatIncludedTaxPolicy(0.19m),
    _ => new SalesTaxPolicy(0.0825m)
};

IPriceFormatter formatter = country switch
{
    "PH" => new PesoFormatter(),
    _ => new DollarFormatter()                  // Germany was forgotten here
};
```

This compiles and runs. A customer in Berlin gets a receipt with German VAT, shown in **dollars**.

- **Nothing ties the objects together.** Each `switch` is correct or wrong on its own.
- **Every new market means finding every `switch`**, and a forgotten one fails silently.
- **Checkout knows every concrete class**, although it only wants to calculate and format.

| Change request | Without an abstract factory |
|---|---|
| Open in a new market | Edit every `switch` that depends on the country |
| Check that a market is complete | Read all the code and hope nothing was missed |
| Test checkout on its own | Impossible without real tax rules and formats |

## 3. Real-World Scenario

An online store uses one checkout for three markets:

| Market | Tax | A price looks like |
|---|---|---|
| Philippines | 12% VAT, already **inside** the price | `₱1,190.00` |
| Germany | 19% VAT, already **inside** the price | `1.190,00 €` |
| United States | Sales tax, **added** at checkout (one rate of 8.25% in this demo) | `$1,190.00` |

So the difference is not only a number. In the US the customer pays **more** than the shelf price.

## 4. Implementation

**The abstract factory.** One method for each kind of object in the family:

```csharp
public interface IMarketFactory
{
    ITaxPolicy CreateTaxPolicy();
    IPriceFormatter CreatePriceFormatter();
}
```

**The abstract products.** What checkout needs, with no mention of a country:

```csharp
public interface ITaxPolicy
{
    TaxBreakdown Calculate(decimal cartTotal);
}

public interface IPriceFormatter
{
    string Format(decimal amount);
}
```

**A concrete factory.** One class per market. The whole family is visible in one place:

```csharp
public sealed class GermanyMarketFactory : IMarketFactory
{
    public ITaxPolicy CreateTaxPolicy() => new VatIncludedTaxPolicy(rate: 0.19m);

    public IPriceFormatter CreatePriceFormatter() => new EuroFormatter();
}
```

**The client.** Checkout receives **one** factory and gets both objects from it. It never asks which market it is in:

```csharp
public sealed class CheckoutService
{
    private readonly ITaxPolicy _taxPolicy;
    private readonly IPriceFormatter _priceFormatter;

    public CheckoutService(IMarketFactory marketFactory)
    {
        ArgumentNullException.ThrowIfNull(marketFactory);

        _taxPolicy = marketFactory.CreateTaxPolicy();
        _priceFormatter = marketFactory.CreatePriceFormatter();
    }

    public IReadOnlyList<ReceiptLine> CreateReceipt(IReadOnlyCollection<CartItem> cart) { /* ... */ }
}
```

**Choosing the market.** One `switch`, in one place, at runtime:

```csharp
IMarketFactory marketFactory = countryCode switch
{
    "PH" => new PhilippinesMarketFactory(),
    "DE" => new GermanyMarketFactory(),
    "US" => new UnitedStatesMarketFactory(),
    _ => throw new InvalidOperationException($"The shop does not sell in '{countryCode}'.")
};

var checkout = new CheckoutService(marketFactory);
```

### Project Structure

```text
AbstractFactory/
├── AbstractFactory/                   # console app
│   ├── Interfaces/      IMarketFactory, ITaxPolicy, IPriceFormatter
│   ├── Factories/       PhilippinesMarketFactory, GermanyMarketFactory, UnitedStatesMarketFactory
│   ├── Taxes/           VatIncludedTaxPolicy, SalesTaxPolicy
│   ├── Formatting/      PesoFormatter, EuroFormatter, DollarFormatter
│   ├── Models/          CartItem, TaxBreakdown, ReceiptLine
│   ├── Services/        CheckoutService
│   └── Program.cs
├── AbstractFactory.Tests/             # xUnit tests, hand-written fakes (no mocking library)
│   ├── Services/        CheckoutServiceTests
│   ├── Taxes/           TaxPolicyTests
│   ├── Formatting/      PriceFormatterTests
│   ├── Models/          CartItemTests
│   └── Fakes/           FakeMarketFactory, CultureScope
└── README.md
```

`AbstractFactory` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Creational/AbstractFactory/AbstractFactory
dotnet test Creational/AbstractFactory/AbstractFactory.Tests
```

The demo waits for **Enter** at the end. It sends the same cart through the same checkout in three markets. The numbers are the same on purpose, so the differences are easy to see; no currency is converted. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════════════════╗
║  Abstract Factory Pattern: Checkout in Three Markets  ║
╚═══════════════════════════════════════════════════════╝

▶ Receipt for PH
────────────────────────────────────────
  Keyboard        : ₱1,000.00
  Mouse           : ₱190.00
  Net             : ₱1,062.50
  Tax             : ₱127.50
  Total to pay    : ₱1,190.00

▶ Receipt for DE
────────────────────────────────────────
  Keyboard        : 1.000,00 €
  Mouse           : 190,00 €
  Net             : 1.000,00 €
  Tax             : 190,00 €
  Total to pay    : 1.190,00 €

▶ Receipt for US
────────────────────────────────────────
  Keyboard        : $1,000.00
  Mouse           : $190.00
  Net             : $1,190.00
  Tax             : $98.18
  Total to pay    : $1,288.18


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class CheckoutService {
        +CreateReceipt(cart) ReceiptLine[]
    }
    class IMarketFactory {
        <<interface>>
        +CreateTaxPolicy() ITaxPolicy
        +CreatePriceFormatter() IPriceFormatter
    }
    class ITaxPolicy {
        <<interface>>
        +Calculate(cartTotal) TaxBreakdown
    }
    class IPriceFormatter {
        <<interface>>
        +Format(amount) string
    }
    class PhilippinesMarketFactory
    class GermanyMarketFactory
    class UnitedStatesMarketFactory
    class VatIncludedTaxPolicy
    class SalesTaxPolicy
    class PesoFormatter
    class EuroFormatter
    class DollarFormatter

    CheckoutService ..> IMarketFactory : gets its family from
    CheckoutService --> ITaxPolicy
    CheckoutService --> IPriceFormatter
    IMarketFactory <|.. PhilippinesMarketFactory
    IMarketFactory <|.. GermanyMarketFactory
    IMarketFactory <|.. UnitedStatesMarketFactory
    ITaxPolicy <|.. VatIncludedTaxPolicy
    ITaxPolicy <|.. SalesTaxPolicy
    IPriceFormatter <|.. PesoFormatter
    IPriceFormatter <|.. EuroFormatter
    IPriceFormatter <|.. DollarFormatter
```

Each factory creates one complete family:

| Factory | Tax policy | Price formatter |
|---|---|---|
| `PhilippinesMarketFactory` | `VatIncludedTaxPolicy` (12%) | `PesoFormatter` |
| `GermanyMarketFactory` | `VatIncludedTaxPolicy` (19%) | `EuroFormatter` |
| `UnitedStatesMarketFactory` | `SalesTaxPolicy` (8.25%) | `DollarFormatter` |

| Participant | Responsibility |
|---|---|
| `IMarketFactory` (abstract factory) | Lists what every market must provide. |
| `PhilippinesMarketFactory`, ... (concrete factories) | Create the matching objects for one market. |
| `ITaxPolicy`, `IPriceFormatter` (abstract products) | What checkout can ask for, whatever the market. |
| `VatIncludedTaxPolicy`, `EuroFormatter`, ... (concrete products) | Do the real work. They know nothing about factories. |
| `CheckoutService` (client) | Builds a receipt using interfaces only. |
| `Program` | Picks the factory, in one place. |

**Flow**

```mermaid
sequenceDiagram
    participant Program
    participant Checkout as CheckoutService
    participant Factory as GermanyMarketFactory
    participant Tax as VatIncludedTaxPolicy
    participant Format as EuroFormatter

    Program->>Checkout: new CheckoutService(factory)
    Checkout->>Factory: CreateTaxPolicy()
    Factory-->>Checkout: 19% VAT, included
    Checkout->>Factory: CreatePriceFormatter()
    Factory-->>Checkout: euro format
    Program->>Checkout: CreateReceipt(cart)
    Checkout->>Tax: Calculate(1190)
    Tax-->>Checkout: net 1000, tax 190
    Checkout->>Format: Format(each amount)
    Format-->>Checkout: "1.190,00 €"
    Checkout-->>Program: receipt lines
```

**Design choices worth noting**

- **Checkout takes the factory, not two separate objects.** With two parameters, a caller could pass German tax and a dollar format. With one factory, there is nothing to mix up.
- **The compiler checks that a market is complete.** A new factory that forgets a method does not compile. A forgotten `switch` case does.
- **Families can share classes.** The Philippines and Germany use the same `VatIncludedTaxPolicy` with a different rate. A `PhilippineTaxPolicy` and a `GermanTaxPolicy` would be the same code twice.
- **The interfaces hide a real difference.** One policy takes the tax out of the price and the other adds it on top. Checkout just reads `Net`, `Tax` and `Total`.
- **Net plus tax is always exactly the total.** For included VAT, only the net amount is rounded and the tax is what remains. Rounding both could lose or gain a cent.
- **Half a cent is rounded up.** .NET rounds `0.825` to `0.82` by default (banker's rounding), which surprises customers. The rounding mode is written out in the code.
- **Formats do not depend on the server.** Each formatter defines its own separators, so a server with German settings still prints `$1,190.00`.

**Adding things: one direction is easy, the other is not**

| Change | What you edit |
|---|---|
| A new **market** (family) | Add one factory, plus any new products it needs, and one line in the `switch`. Checkout does not change. |
| A new **kind of product**, such as `CreateAddressFormatter()` | The interface and **every** factory. |

This is the main trade-off of the pattern. Use it when new families are more likely than new kinds of product.

**Testing** uses xUnit with hand-written fakes. 28 test cases (each `[InlineData]` or `[MemberData]` row counts). The tests were also checked by putting 26 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Families | The full receipt of each market, so a wrong rate, tax rule or format turns a test red |
| Independence | Checkout works unchanged with a market that exists only in the tests |
| Tax rules | Tax inside or on top of the price, net plus tax equals the price, half a cent, free cart, negative rates and amounts |
| Formats | Thousands, two decimals, zero, same result on a comma-decimal culture |
| Input rules | Null factory, null or empty cart, blank name, negative price, fractions of a cent |

## 6. When to Use It

- You have **several objects that must match**, and mixing them is a bug.
- There are **several families**, chosen at runtime or by configuration: markets, databases (connection + command), UI themes (button + checkbox), cloud providers (storage + queue).
- You expect **new families**, and the client should not change for them.

Skip it when:

- You create only **one kind of object**. A **Factory Method** or simple factory is enough.
- There is only **one family** and no sign of a second.
- The families differ **only in values**, not in behavior. A settings record (`Rate`, `CurrencySymbol`) is simpler.
- The objects **do not need to match**. Then inject them separately.

**Common pitfalls**

1. **The client checks the concrete factory** (`if (factory is GermanyMarketFactory)`), which brings the `switch` back.
2. **The client creates one of the products itself**, so the family is no longer guaranteed.
3. **One factory for everything.** An interface with ten unrelated `Create` methods is not a family.
4. **Copying product classes per family** when a parameter would do.
5. **`throw new NotSupportedException()`** in a factory method. If a market cannot provide a product, the interface is wrong.

## 7. Pros and Cons

**Pros**

- **Objects always match**, because they come from the same factory.
- **A new market does not touch checkout.**
- **The country decision is made once**, not in every class.
- **Easy to test:** pass a small fake factory.

**Cons**

- Many small types: 3 interfaces and 8 classes for 3 markets.
- A new kind of product changes every factory.
- One more step to follow when reading the code.

**Known limits**

- **Tax rules are simplified.** There are no reduced rates or exemptions, and real US sales tax depends on the address.
- **Tax is calculated on the whole cart**, not per item.
- **No currency conversion.** A real shop has separate prices per market.
- **The rates are in the code.** Rates change, so a real shop would load them from configuration.
- **`Net`, `Tax` and `Total to pay` are always in English.** Translated labels would be a good third product.

## 8. Alternatives

| Approach | Difference |
|---|---|
| Factory Method / simple factory | Creates **one** kind of object. Abstract Factory creates **several that belong together**. |
| Settings record per market | Simpler, when only values differ. Not enough when behavior differs, as with tax inside or on top of the price. |
| Builder | Assembles **one complex object** step by step. |
| Strategy | Swaps **one** algorithm. Each `ITaxPolicy` is a strategy; the factory makes sure it arrives with the right partner. |
| Bridge | Lets two sides combine **freely**. Abstract Factory does the opposite: it **prevents** free combinations. |
| DI container with keyed services | .NET can register services per key (`AddKeyedSingleton`). Handy, but every service is requested separately, so nothing guarantees that they match. |

**Compared with this repository's Factory Method example:** `PaymentFactory.Create(method)` returns *one* payment, picked by a parameter. `IMarketFactory` has *several* `Create` methods, and you pick the **factory** instead.

> **Factory Method asks "which one?". Abstract Factory asks "which set?".**

## 9. Key Takeaways

- Use it when objects come in **families that must not be mixed**.
- Give the client **one factory**, not the separate objects.
- Choose the factory **once**, at the edge of the application.
- New family: easy. New kind of product: every factory changes.
- Families may **share** product classes.
- If only the values differ, use a **settings record** instead.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Abstract Factory](https://refactoring.guru/design-patterns/abstract-factory)
- [Microsoft Learn: `MidpointRounding`](https://learn.microsoft.com/dotnet/api/system.midpointrounding)
- [Microsoft Learn: `NumberFormatInfo`](https://learn.microsoft.com/dotnet/api/system.globalization.numberformatinfo)
