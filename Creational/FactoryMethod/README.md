# Factory Method Pattern

> A C# / .NET example of a payment system where checkout code never creates, or even knows about, concrete payment classes.

## 1. Intent

Move the decision of *which object to create* out of the code that *uses* the object. The client asks a factory for something that satisfies an interface and works with it, without depending on any concrete class.

> **Note:** This project is closer to a **Simple Factory** than the classic GoF Factory Method. One `PaymentFactory` selects the implementation, instead of creator subclasses overriding a factory method. See [Alternatives](#8-alternatives).

## 2. Problem

An app supports several payment methods. Without a factory, `CheckoutService` creates each one itself:

```csharp
if (method == PaymentMethod.Card)
    payment = new CardPayment();
else if (method == PaymentMethod.GCash)
    payment = new GCashPayment();
else if (method == PaymentMethod.CashOnDelivery)
    payment = new CashOnDeliveryPayment();
```

Every new payment method means editing checkout, and checkout is coupled to every concrete payment class and its dependencies (Stripe client, GCash gateway, and so on).

## 3. Real-World Scenario

An online store lets customers pay by **card** (via Stripe), **GCash**, or **cash on delivery**. Each method works differently: card and GCash call an external gateway, while cash on delivery collects the money later. Checkout only needs to say "pay this order with method X" and get back a result.

## 4. Implementation

**The common contract.** Each payment declares which method it handles and returns a `PaymentResult`:

```csharp
public interface IPayment
{
    PaymentMethod Method { get; }
    Task<PaymentResult> PayAsync(Order order, CancellationToken ct = default);
}

public record PaymentResult(bool IsSuccess, PaymentProviderStatus Status, string? ErrorMessage, bool IsDeferred = false);
```

**The factory.** It receives every registered `IPayment` and returns the one that matches:

```csharp
public interface IPaymentFactory
{
    IPayment Create(PaymentMethod method);
}

public class PaymentFactory : IPaymentFactory
{
    private readonly IEnumerable<IPayment> _payments;

    public PaymentFactory(IEnumerable<IPayment> payments)
    {
        _payments = payments;
    }

    public IPayment Create(PaymentMethod method)
    {
        return _payments.FirstOrDefault(payment => payment.Method == method)
            ?? throw new ArgumentException($"Unknown method: {method}");
    }
}
```

**A concrete payment.** It translates the third-party response into your own `PaymentResult`:

```csharp
public class CardPayment : IPayment
{
    public PaymentMethod Method { get; } = PaymentMethod.Card;
    private readonly StripeClient _stripeClient;

    public CardPayment(StripeClient client)
    {
        _stripeClient = client;
    }

    public async Task<PaymentResult> PayAsync(Order order, CancellationToken ct = default)
    {
        var response = await _stripeClient.ChargeAsync(order.CardToken, order.Total, ct);
        return new PaymentResult(response.IsSuccess, response.Status, response.ErrorMessage);
    }
}
```

**The client.** `CheckoutService` depends only on the factory and the interface, and it owns the order-status decision:

```csharp
public async Task<PaymentResult> PayAsync(Order order, PaymentMethod method, CancellationToken ct = default)
{
    var payment = _paymentFactory.Create(method);
    var result = await payment.PayAsync(order, ct);

    order.Status = result switch
    {
        { IsSuccess: false } => OrderStatus.PaymentFailed,
        { IsDeferred: true } => OrderStatus.PendingPayment,
        _ => OrderStatus.Paid
    };

    return result;
}
```

**Registration.** Implementations are added to DI, and the factory receives them as `IEnumerable<IPayment>`:

```csharp
builder.Services.AddTransient<IPaymentFactory, PaymentFactory>();
builder.Services.AddTransient<IPayment, CardPayment>();
builder.Services.AddTransient<IPayment, GCashPayment>();
builder.Services.AddTransient<IPayment, CashOnDeliveryPayment>();
```

### Project Structure

```text
FactoryMethod/
├── FactoryMethod/                     # console app
│   ├── Enums/          PaymentMethod, OrderStatus, PaymentProviderStatus
│   ├── Factory/        IPaymentFactory, PaymentFactory
│   ├── Integrations/
│   │   ├── GCash/      GCashGateway, GCashGatewayResponse (SIMULATED)
│   │   └── Stripe/     StripeClient, StripeClientResponse (SIMULATED)
│   ├── Interfaces/     IPayment
│   ├── Models/         Order
│   ├── Options/        StripeClientOptions, GCashGatewayOptions
│   ├── Payments/       CardPayment, GCashPayment, CashOnDeliveryPayment, PaymentResult
│   ├── Services/       CheckoutService
│   ├── appsettings.json
│   ├── GlobalUsings.cs
│   └── Program.cs
├── FactoryMethod.Tests/               # xUnit + Moq tests
│   ├── PaymentFactoryTests.cs
│   └── CheckoutServiceTests.cs
└── README.md
```

The demo console output helper (`DemoConsole`) comes from a separate `Shared` project, referenced by `FactoryMethod.csproj`.

### Configuration

Gateway credentials use the Options pattern with validation on startup, so a missing value stops the app immediately. `appsettings.json` holds empty values only, so **the demo does not start until you set all three values once**. Both gateways are simulated and never check them, so any text works. Never commit real keys.

```bash
# Local development (user secrets), from the repository root
dotnet user-secrets set "StripeClient:ApiKey" "demo" --project Creational/FactoryMethod/FactoryMethod
dotnet user-secrets set "GCashGateway:MerchantId" "demo" --project Creational/FactoryMethod/FactoryMethod
dotnet user-secrets set "GCashGateway:MerchantSecret" "demo" --project Creational/FactoryMethod/FactoryMethod

# Or environment variables, as in production
export StripeClient__ApiKey="<key>"
export GCashGateway__MerchantId="<id>"
export GCashGateway__MerchantSecret="<secret>"
```

If both are set, the user secrets win.

### Running

```bash
dotnet run --project Creational/FactoryMethod/FactoryMethod
dotnet test Creational/FactoryMethod/FactoryMethod.Tests
```

The demo waits for **Enter** at the end. It pays one order with each method; the simulated gateways take about a second each. The `info:` lines come from the .NET host and can appear in a slightly different place. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
info: Microsoft.Hosting.Lifetime[0]
      Hosting environment: Production
info: Microsoft.Hosting.Lifetime[0]
      Content root path: <current folder>

╔═══════════════════════════════════════════════════╗
║  Factory Method Pattern: Payment Processing Demo  ║
╚═══════════════════════════════════════════════════╝

▶ Paying with Card
────────────────────────────────────────
  Status before   : Pending
  ⚙  Charging 100.00 to card token: tok*****123
  ✔  Payment succeeded
  Status after    : Paid

▶ Paying with GCash
────────────────────────────────────────
  Status before   : Pending
  ⚙  Creating GCash payment of 100.00 for mobile number: 123*****890
  ✔  Payment succeeded
  Status after    : Paid

▶ Paying with CashOnDelivery
────────────────────────────────────────
  Status before   : Pending
  ⚙  Processing cash payment for order with total: 100.00
  ✔  Payment succeeded
  Status after    : PendingPayment

▶ Summary
────────────────────────────────────────
  Method          Success  Order Status
  -----------------------------------------
  Card            Yes      Paid
  GCash           Yes      Paid
  CashOnDelivery  Yes      PendingPayment

info: Microsoft.Hosting.Lifetime[0]
      Application is shutting down...

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class IPayment {
        <<interface>>
        +Method PaymentMethod
        +PayAsync(Order, CancellationToken) Task~PaymentResult~
    }
    class IPaymentFactory {
        <<interface>>
        +Create(PaymentMethod) IPayment
    }
    class PaymentFactory
    class CheckoutService

    IPayment <|.. CardPayment
    IPayment <|.. GCashPayment
    IPayment <|.. CashOnDeliveryPayment
    IPaymentFactory <|.. PaymentFactory
    PaymentFactory o-- IPayment : registered implementations
    CheckoutService --> IPaymentFactory
```

| Participant | Responsibility |
|---|---|
| `IPayment` | Common contract for every payment method. |
| `CardPayment`, `GCashPayment`, `CashOnDeliveryPayment` | Concrete products. Each talks to its own provider, or none, and returns a `PaymentResult`. |
| `IPaymentFactory` / `PaymentFactory` | Picks the registered `IPayment` whose `Method` matches the request. |
| `CheckoutService` | The client. Asks the factory for a payment, runs it, and sets the order status. |

**Flow**

1. `CheckoutService.PayAsync(order, method)` asks the factory to `Create(method)`.
2. The factory searches the injected `IEnumerable<IPayment>` and returns the match, or throws `ArgumentException` for an unknown method.
3. `CheckoutService` calls `PayAsync` on the returned `IPayment`. It never learns which concrete class it got.
4. The payment returns a `PaymentResult`, and `CheckoutService` maps it to an order status:

| Result | Order status |
|---|---|
| `IsSuccess = false` | `PaymentFailed` |
| `IsSuccess = true`, `IsDeferred = true` (cash on delivery) | `PendingPayment` |
| `IsSuccess = true` | `Paid` |

Payments only *report*. `CheckoutService` is the single place that updates the status, so a new payment method can't forget to do it.

**Adding a payment method:** add a `PaymentMethod` value, create a class that implements `IPayment`, and register it with `AddTransient<IPayment, ...>()`. `CheckoutService` and `PaymentFactory` don't change.

**Testing** uses xUnit and Moq:

| Class | What is tested |
|---|---|
| `PaymentFactory` | Returns the matching payment for each `PaymentMethod` (`[Theory]`), and throws `ArgumentException` for an unknown method. |
| `CheckoutService` | Failed, successful and deferred results set the right order status, and `PayAsync` is invoked exactly once (`Verify`). |

## 6. When to Use It

- Several implementations share one interface.
- The client shouldn't depend on concrete classes or their constructors.
- Selection logic should live in one place.
- New implementations will keep being added.

Skip it for simple, one-off object creation, where it only adds classes.

## 7. Pros and Cons

**Pros**

- **Low coupling:** the client depends on abstractions only.
- **Open for extension:** adding a payment method doesn't touch checkout.
- **Centralized selection:** one place decides which implementation is used.
- **Testable:** the client and the factory can each be tested in isolation with mocks.

**Cons**

- More types and indirection than a plain `new`.
- Overkill when there are only one or two implementations that rarely change.
- With DI-based lookup, a missing registration surfaces at runtime (`ArgumentException`), not at compile time.
- `PaymentMethod` and the matching `IPayment` must be kept in sync by hand.

## 8. Alternatives

| Approach | Difference |
|---|---|
| Direct creation (`new`) | Simplest, but couples the client to concrete classes. |
| **Simple Factory** (this project) | One class selects the implementation from a parameter. |
| Factory Method (GoF) | Creator subclasses override a method to decide what to create. |
| Abstract Factory | Creates families of related objects. |
| Strategy | Swaps behavior at runtime. It is about algorithms, not creation. Here, `IPayment` also acts as a Strategy. |
| Adapter | Wraps a third-party API behind your own interface, for example `IStripeGateway`. This would let you unit test `CardPayment`'s response mapping. |

## 9. Key Takeaways

- Separate *creating* an object from *using* it.
- Depend on interfaces, not concrete classes.
- Let DI provide the implementations and let the factory choose between them.
- Keep one owner for cross-cutting decisions, such as order status, so new implementations can't forget them.
- Translate third-party responses into your own types at the boundary.
- Use a pattern when it solves a real design problem, not just to add classes.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Factory Method](https://refactoring.guru/design-patterns/factory-method)
- [Microsoft Learn: Dependency injection in .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
