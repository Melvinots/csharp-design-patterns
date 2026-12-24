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

public class PaymentFactory(IEnumerable<IPayment> payments) : IPaymentFactory
{
    public IPayment Create(PaymentMethod method) =>
        payments.FirstOrDefault(p => p.Method == method)
            ?? throw new ArgumentException($"Unknown method: {method}");
}
```

**A concrete payment.** It translates the third-party response into your own `PaymentResult`:

```csharp
public class CardPayment(StripeClient stripe) : IPayment
{
    public PaymentMethod Method => PaymentMethod.Card;

    public async Task<PaymentResult> PayAsync(Order order, CancellationToken ct = default)
    {
        var response = await stripe.ChargeAsync(order.CardToken, order.Total, ct);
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
├── Enums/          PaymentMethod, OrderStatus, PaymentProviderStatus
├── Factory/        IPaymentFactory, PaymentFactory
├── Integrations/
│   ├── GCash/      GCashGateway, GCashGatewayResponse
│   └── Stripe/     StripeClient, StripeClientResponse
├── Interfaces/     IPayment
├── Models/         Order
├── Options/        StripeClientOptions, GCashGatewayOptions
├── Payments/       CardPayment, GCashPayment, CashOnDeliveryPayment, PaymentResult
├── Services/       CheckoutService
├── GlobalUsings.cs
└── Program.cs

FactoryMethod.Tests/
├── PaymentFactoryTests.cs
└── CheckoutServiceTests.cs
```

The demo console output helper (`DemoConsole`) comes from a separate `Shared` project, referenced by `FactoryMethod.csproj`.

### Configuration

Gateway credentials use the Options pattern with validation on startup, so a missing value stops the app immediately. `appsettings.json` holds empty values only. Never commit real keys.

```bash
# Local development (user-secrets)
dotnet user-secrets set "StripeClient:ApiKey" "<key>"
dotnet user-secrets set "GCashGateway:MerchantId" "<id>"
dotnet user-secrets set "GCashGateway:MerchantSecret" "<secret>"

# Production: environment variables
export StripeClient__ApiKey="<key>"
```

### Running

```bash
dotnet run --project Creational/FactoryMethod/FactoryMethod
dotnet test Creational/FactoryMethod/FactoryMethod.Tests
```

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