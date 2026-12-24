# Adapter Pattern

> A C# / .NET example of making two incompatible shipping carriers look identical to checkout, by wrapping each one in an adapter that translates to an interface we own.

## 1. Intent

Convert the interface of a class into the interface that clients expect, so classes that could not work together because of incompatible interfaces can.

> **Note:** This project uses an **object adapter** (the adapter *holds* the vendor client), the form used in .NET, where classes are single-inheritance. The GoF book also describes a *class adapter* that inherits from the vendor class. See [Alternatives](#8-alternatives).

## 2. Problem

Checkout needs a shipping price. Two carriers can provide one, and neither can be changed because they are third-party code:

| | Legacy carrier | Swift carrier |
|---|---|---|
| Call | `LegacyShippingRates.GetRate(from, to, kg)` (static) | `await SwiftShip.QuoteAsync(request)` |
| Style | Synchronous | Asynchronous |
| Success | the text `"RATE:123.50\|CUR:PHP"` | a `Quote` object |
| Failure | the text `"ERR:E17"` | `Quote.Error` is set |

Calling them directly from business code means:

```csharp
string reply = LegacyShippingRates.GetRate(from, to, kg);
if (reply.StartsWith("ERR:")) { ... }
var parts = reply.Split('|');            // parsing, vendor format, in business code
decimal amount = decimal.Parse(parts[0].Replace("RATE:", ""));
```

- Every caller knows each carrier's quirks, and parses its text.
- Adding or replacing a carrier means editing every caller.
- When the vendor changes its format, every copy of the parser breaks, in different ways.
- Nothing can be tested without calling the vendor.

## 3. Real-World Scenario

An online store lets the customer pick a carrier at checkout. Checkout must show a price in the same way whichever carrier is chosen, reject bad input the same way, and handle carrier failures the same way. A third carrier will be added next quarter.

## 4. Implementation

**The target interface.** It is shaped by what checkout needs (a price, or a failure), not by either carrier's API:

```csharp
public interface IShippingRateProvider
{
    Task<ShippingRate> GetRateAsync(string fromZip, string toZip, double weightKg, CancellationToken ct = default);
}

public sealed record ShippingRate(decimal Amount, string Currency);
```

**The adapters.** Each one wraps a vendor and translates in both directions: our request into the vendor's call, and the vendor's reply and errors into our types.

```csharp
public sealed class LegacyShippingRateAdapter : IShippingRateProvider
{
    private readonly Func<string, string, double, string?> _getRate;

    public LegacyShippingRateAdapter() : this(LegacyShippingRates.GetRate) { }

    // The vendor method is static and cannot be faked, so tests pass in their own delegate.
    public LegacyShippingRateAdapter(Func<string, string, double, string?> getRate) => _getRate = getRate;

    // "RATE:123.50|CUR:PHP" -> ShippingRate(123.50, "PHP");  "ERR:E17" -> ShippingRateProviderException
}

public sealed class SwiftShippingRateAdapter : IShippingRateProvider
{
    // Builds a ShipmentRequest, awaits the quote, maps Quote -> ShippingRate,
    // and wraps vendor failures in ShippingRateProviderException (original kept as InnerException).
}
```

**Choosing an adapter.** DI builds both adapters under a key, and a small factory picks one at runtime:

```csharp
services.AddKeyedSingleton<IShippingRateProvider>(Carrier.Legacy, (_, _) => new LegacyShippingRateAdapter());
services.AddKeyedSingleton<IShippingRateProvider>(Carrier.Swift,  (_, _) => new SwiftShippingRateAdapter(new SwiftShip()));
services.AddSingleton<IShippingRateProviderFactory, ShippingRateProviderFactory>();
services.AddTransient<CheckoutService>();
```

```csharp
public IShippingRateProvider Create(Carrier carrier)
    => _services.GetKeyedService<IShippingRateProvider>(carrier)
       ?? throw new ArgumentOutOfRangeException(nameof(carrier), carrier, "No shipping rate provider is registered for this carrier.");
```

**The client.** Checkout knows nothing about either vendor:

```csharp
var rate = await checkout.CalculateShippingAsync(Carrier.Swift, "1000", "4000", 2.5);
// ShippingRate { Amount = 112.5, Currency = PHP }
```

### Project Structure

```text
Adapter/
├── Adapter/                           # console app
│   ├── Adapters/    LegacyShippingRateAdapter, SwiftShippingRateAdapter, ShippingRateMapper
│   ├── Exceptions/  ShippingRateProviderException
│   ├── Interfaces/  IShippingRateProvider, IShippingRateProviderFactory
│   ├── Models/      ShippingRate, Carrier
│   ├── Services/    CheckoutService, ShippingRateProviderFactory
│   ├── Vendor/      Legacy/ and Swift/ (SIMULATED third-party code)
│   └── Program.cs
├── Adapter.Tests/                     # xUnit tests
│   ├── Adapters/    LegacyShippingRateAdapterTests, SwiftShippingRateAdapterTests
│   ├── Services/    CheckoutServiceTests, ShippingRateProviderFactoryTests
│   └── Fakes/       FakeShippingRateProvider, FakeShippingRateProviderFactory, CultureScope
└── README.md
```

The classes under `Vendor/` stand in for third-party libraries. In a real project they would come from a NuGet package or DLL, and you could not edit them.

### Running

```bash
dotnet run --project Structural/Adapter/Adapter
dotnet test Structural/Adapter/Adapter.Tests
```

The demo waits for **Enter** at the end. It asks both carriers for the same parcel, and then sends an invalid weight. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════════════╗
║  Adapter Pattern: Shipping Rate Integration Demo  ║
╚═══════════════════════════════════════════════════╝

▶ Calculating shipping rates...
────────────────────────────────────────
  Legacy          : 2.5 kg, 1000 -> 4000: 125.00 PHP
  Swift           : 2.5 kg, 1000 -> 4000: 112.50 PHP
  Swift           : 0 kg, 1000 -> 4000
  Rejected before reaching any carrier: weightKg

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class IShippingRateProvider {
        <<interface>>
        +GetRateAsync(fromZip, toZip, weightKg, ct) ShippingRate
    }
    class LegacyShippingRateAdapter {
        +GetRateAsync(fromZip, toZip, weightKg, ct) ShippingRate
    }
    class SwiftShippingRateAdapter {
        +GetRateAsync(fromZip, toZip, weightKg, ct) ShippingRate
    }
    class LegacyShippingRates {
        <<vendor, static>>
        +GetRate(from, to, kg) string
    }
    class SwiftShip {
        <<vendor>>
        +QuoteAsync(request) Quote
    }
    class IShippingRateProviderFactory {
        <<interface>>
        +Create(carrier) IShippingRateProvider
    }
    class CheckoutService {
        +CalculateShippingAsync(carrier, from, to, kg, ct) ShippingRate
    }

    IShippingRateProvider <|.. LegacyShippingRateAdapter
    IShippingRateProvider <|.. SwiftShippingRateAdapter
    LegacyShippingRateAdapter ..> LegacyShippingRates : wraps
    SwiftShippingRateAdapter --> SwiftShip : wraps
    IShippingRateProviderFactory ..> IShippingRateProvider : selects
    CheckoutService --> IShippingRateProviderFactory
    CheckoutService --> IShippingRateProvider : uses
```

| Participant | Responsibility |
|---|---|
| `IShippingRateProvider` (target) | The interface checkout wants. Shaped by our needs. |
| `LegacyShippingRates`, `SwiftShip` (adaptees) | The vendor code. Cannot be changed. |
| `LegacyShippingRateAdapter`, `SwiftShippingRateAdapter` | Translate between our interface and one vendor. No business rules. |
| `ShippingRateMapper` | Validates vendor values (no negative rates, three-letter currency) while mapping to `ShippingRate`. |
| `ShippingRateProviderFactory` | Picks the adapter for a `Carrier` at runtime. |
| `CheckoutService` (client) | Validates input once, picks a provider, asks for a rate. |

**Flow**

1. The client calls `CalculateShippingAsync(Carrier.Legacy, "1000", "4000", 2.5)`.
2. `CheckoutService` validates the input (blank zips, zero, negative or non-finite weight) before any carrier is involved.
3. The factory returns the adapter registered for that carrier.
4. The adapter calls its vendor in the vendor's own way, and translates the reply into a `ShippingRate`, or the failure into a `ShippingRateProviderException`.
5. The client receives either a `ShippingRate` or a `ShippingRateProviderException`. It never sees `"ERR:E17"`, `Quote.Error`, or an `HttpRequestException`.

**Design choices worth noting**

- **The interface is shaped by our needs.** Test it by asking whether a third carrier could implement it without pretending. It exposes a price and one exception type, not a text format or a vendor object.
- **Errors are translated too.** Vendor exceptions are wrapped in `ShippingRateProviderException` with the original kept as `InnerException`, so callers handle one type and logs keep the details. `OperationCanceledException` is never wrapped, because cancellation is not a failure.
- **The adapter's output is checked.** A vendor can send a negative rate or an empty currency. Adapters reject these instead of passing them on.
- **Strict, culture-independent parsing.** The legacy format is parsed with the invariant culture and `NumberStyles.AllowDecimalPoint`. Lenient parsing reads `"125,00"` as 12,500 because a comma is treated as a thousands separator. A regression test covers this.
- **Faulted tasks, not synchronous throws.** The legacy call is synchronous, but the adapter reports errors through the returned `Task`, exactly like a genuinely asynchronous provider.
- **Cancellation is honoured even if the vendor ignores it.** The Swift call takes no token, so the adapter uses `WaitAsync(ct)` to stop waiting.
- **No business rules in adapters.** Input validation lives once in `CheckoutService`, so every carrier treats bad input the same way.
- **Delegate seams for testing.** The vendor method is static and the vendor class is concrete, so neither can be faked. Each adapter accepts a delegate, while its default constructor wires up the real vendor.
- **Adapter translates, Factory selects.** The two patterns do different jobs and compose.

**Testing** uses xUnit with hand-written fakes that record their calls:

| Area | Scenarios covered |
|---|---|
| Legacy adapter, replies | Valid reply, lower-case currency normalized, arguments passed to the vendor, `ERR:` reply |
| Legacy adapter, bad data | Null, empty, whitespace, garbage, missing parts, extra parts, swapped parts, negative rate, thousands separator, comma decimal, empty or invalid currency |
| Legacy adapter, behavior | Vendor exception wrapped with the original kept, faulted `Task` rather than synchronous throw, already-cancelled token skips the vendor |
| Legacy adapter, locale | Correct on a comma-decimal machine, including through the real default vendor |
| Swift adapter | Valid quote, request built from arguments, `Quote.Error`, null quote, invalid amount or currency, vendor exception wrapped (asynchronous and synchronous), vendor cancellation not wrapped, already-cancelled token, a never-completing vendor call ends on cancel |
| Factory | Returns the provider registered for each carrier, unknown or unregistered carrier throws |
| `CheckoutService` | Returns the provider's rate, calls only the requested carrier, forwards arguments and token, propagates the provider exception, blank zip or invalid weight is rejected before any provider is called |

## 6. When to Use It

- You must use a class that **you cannot change** (a vendor DLL, an SDK, another team's service, a legacy system) and its interface does not match what your code expects.
- The vendor may be **replaced or supplemented** later.
- You want vendor details **out of your business logic**, and your logic **testable** without the vendor.
- Several incompatible classes must be used **interchangeably**.

Skip it when:

- You **own the code**. Change the class to fit instead.
- The interfaces **already match**.
- It is **one trivial call** used in one place, and a wrapper would only add a layer.
- The "adapter" would contain **business rules**. Adapters translate. They do not decide.

**Common pitfalls**

1. **A leaky interface.** The interface copies the vendor's methods or types, so you have only moved the problem.
2. **Business logic in the adapter**, such as pricing or stock rules.
3. **Letting vendor exceptions escape.**
4. **Creating the adapter with `new` inside the consumer.** Inject it.
5. **Adapting code you own** instead of fixing it.
6. **Passing vendor data through unchecked.**
7. **Locale-sensitive parsing or formatting** of vendor text.

## 7. Pros and Cons

**Pros**

- **Isolates the vendor:** one place knows its format, quirks and errors.
- **Replaceable:** adding or swapping a carrier means one new class and one registration.
- **Testable:** business code depends on an interface that can be faked.
- **Consistent:** every carrier looks the same to the client, including how it fails.
- **Single responsibility:** translation is separate from business logic.

**Cons**

- An extra class and indirection per vendor.
- The interface can only expose what **all** vendors can provide. Vendor-specific features need extra design.
- The adapter must be kept in sync when the vendor changes.
- A bad interface leaks the vendor anyway.

## 8. Alternatives

| Approach | Difference |
|---|---|
| Call the vendor directly | Simplest, but every caller knows the vendor. Fine for one trivial use. |
| Change the class | If you own it, make it implement the interface. No wrapper needed. |
| **Object adapter** (this project) | The adapter holds the vendor client and translates. |
| Class adapter | Inherits from the vendor class and implements the interface. Needs multiple inheritance in the GoF form, and the vendor class must be non-sealed. |
| Decorator | Keeps the **same** interface and adds behavior (logging, caching). |
| Proxy | Keeps the **same** interface and controls access (lazy load, security). |
| Facade | Presents a **new, simpler** interface over several classes. |
| Anti-corruption layer | The Adapter idea applied at a larger scale: a whole translation layer between two systems or domains. |

> **Adapter changes the interface. Decorator and Proxy keep it. Facade simplifies it.**

## 9. Key Takeaways

- Use an adapter when you cannot change a class and its interface does not fit.
- If you can edit the code, edit it. If you cannot, adapt it.
- Shape the target interface by **your** needs, not by the vendor's API.
- Translate data **and** errors. Keep the original exception as the `InnerException`.
- Keep business rules out of adapters. Validate once, in the service.
- Validate what the vendor returns, and parse its text strictly and culture-independently.
- Adapter translates, Factory selects. DI builds, the factory chooses, the adapter translates.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Adapter](https://refactoring.guru/design-patterns/adapter)
- [Microsoft Learn: Keyed services in .NET dependency injection](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection#keyed-services)
- [Microsoft Learn: Globalization and culture, numbers](https://learn.microsoft.com/en-us/dotnet/standard/base-types/parsing-numeric)
