# Strategy Pattern

> A C# / .NET example of promo codes in a shopping cart: every kind of discount is its own small class, and the cart can switch between them at runtime without knowing which one it has.

## 1. Intent

Define a family of algorithms, put each one in its own class, and make them **interchangeable**.

An *algorithm* here is simply "a way to do a calculation". The cart needs *a* discount. How it is calculated can vary.

> **Note:** Here the strategy is `IDiscountStrategy`, and the class that uses it (the *context*) is `ShoppingCart`. The concrete strategies are `NoDiscount`, `PercentageDiscount`, `FixedAmountDiscount` and `BuyTwoGetOneFreeDiscount`.

## 2. Problem

A shop starts with one promotion. A year later, the cart looks like this:

```csharp
public decimal GetDiscount()
{
    if (_promoType == "percentage")
        return Subtotal * _percent / 100;
    else if (_promoType == "fixed")
        return Subtotal >= _minimumSpend ? _amount : 0;
    else if (_promoType == "3for2")
    {
        // ...a loop over the items
    }

    return 0;
}
```

- **Every promotion changes the cart**, so each one can break the others.
- **The cart carries everyone's data.** `_percent`, `_amount` and `_minimumSpend` are all there, but only one or two are used at a time.
- **An unknown type gives no discount** and no error.
- **One discount cannot be tested alone.** Every test needs a full cart.

| Change request | Without a strategy |
|---|---|
| A new kind of promotion | Another `else if` and more fields in the cart |
| Use the discounts outside the cart, for example in a report | Copy the code |
| Test "3 for 2" | Build a cart and set the right type |

## 3. Real-World Scenario

An online store runs several promotions. The customer types a promo code at checkout, and can try another one:

| Code | Rule |
|---|---|
| `SAVE10` | 10% off everything |
| `WELCOME200` | 200 off, if the cart is worth at least 1000 |
| `3FOR2` | Every third piece of the same product is free |

Only one code counts at a time. Marketing invents new promotions often.

## 4. Implementation

**The strategy.** One method that every discount has in common:

```csharp
public interface IDiscountStrategy
{
    decimal Calculate(IReadOnlyCollection<CartItem> items);
}
```

**The concrete strategies.** Each holds only its own data and rule:

```csharp
public sealed class FixedAmountDiscount : IDiscountStrategy
{
    // ...a constructor that validates and stores _amount and _minimumSpend

    public decimal Calculate(IReadOnlyCollection<CartItem> items)
        => items.Sum(item => item.LineTotal) >= _minimumSpend ? _amount : 0m;
}

public sealed class BuyTwoGetOneFreeDiscount : IDiscountStrategy
{
    public decimal Calculate(IReadOnlyCollection<CartItem> items)
        => items
            .GroupBy(item => (item.Name, item.UnitPrice))
            .Sum(product => product.Sum(item => item.Quantity) / 3 * product.Key.UnitPrice);
}
```

`7 / 3` is `2` for whole numbers in C#, which is exactly the number of free pieces.

**The context.** The cart holds one strategy and lets it do the calculation:

```csharp
public sealed class ShoppingCart
{
    private readonly List<CartItem> _items = [];
    private IDiscountStrategy _discountStrategy = new NoDiscount();

    public decimal Discount
    {
        get
        {
            var discount = _discountStrategy.Calculate(_items);

            if (discount < 0)
                throw new InvalidOperationException("A discount cannot be negative.");

            return Math.Min(Math.Round(discount, 2, MidpointRounding.AwayFromZero), Subtotal);
        }
    }

    public decimal Total => Subtotal - Discount;

    public void ApplyDiscount(IDiscountStrategy discountStrategy)
        => _discountStrategy = discountStrategy ?? throw new ArgumentNullException(nameof(discountStrategy));
}
```

**Choosing the strategy.** One `switch`, outside the cart:

```csharp
static IDiscountStrategy GetDiscount(string promoCode) => promoCode switch
{
    "(none)" => new NoDiscount(),
    "SAVE10" => new PercentageDiscount(10m),
    "WELCOME200" => new FixedAmountDiscount(200m, minimumSpend: 1000m),
    "3FOR2" => new BuyTwoGetOneFreeDiscount(),
    _ => throw new InvalidOperationException($"Unknown promo code '{promoCode}'.")
};

cart.ApplyDiscount(GetDiscount("SAVE10"));
```

There is still a `switch`, but it only **chooses**. It contains no discount rules, and it exists once.

### Project Structure

```text
Strategy/
├── Strategy/                          # console app
│   ├── Carts/           ShoppingCart, CartItem
│   ├── Discounts/       IDiscountStrategy, NoDiscount, PercentageDiscount,
│   │                    FixedAmountDiscount, BuyTwoGetOneFreeDiscount
│   └── Program.cs
├── Strategy.Tests/                    # xUnit tests, hand-written fakes (no mocking library)
│   ├── Carts/           ShoppingCartTests
│   ├── Discounts/       DiscountTests
│   └── Fakes/           FakeDiscount
└── README.md
```

`Strategy` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/Strategy/Strategy
dotnet test Behavioral/Strategy/Strategy.Tests
```

The demo waits for **Enter** at the end. It tries every code on a large cart and then on a small one. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔════════════════════════════════════════════════════╗
║  Strategy Pattern: Promo Codes in a Shopping Cart  ║
╚════════════════════════════════════════════════════╝

▶ 3 T-shirts and 2 pairs of socks
────────────────────────────────────────
  Promo code  Subtotal  Discount  Total
  -----------------------------------------
  (none)      1400.00   0.00      1400.00
  SAVE10      1400.00   140.00    1260.00
  WELCOME200  1400.00   200.00    1200.00
  3FOR2       1400.00   400.00    1000.00

▶ Only 2 pairs of socks: the same codes, other results
────────────────────────────────────────
  Promo code  Subtotal  Discount  Total
  ----------------------------------------
  (none)      200.00    0.00      200.00
  SAVE10      200.00    20.00     180.00
  WELCOME200  200.00    0.00      200.00
  3FOR2       200.00    0.00      200.00


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class ShoppingCart {
        -IDiscountStrategy _discountStrategy
        +Subtotal decimal
        +Discount decimal
        +Total decimal
        +Add(item)
        +ApplyDiscount(discountStrategy)
    }
    class CartItem {
        +Name string
        +UnitPrice decimal
        +Quantity int
        +LineTotal decimal
    }
    class IDiscountStrategy {
        <<interface>>
        +Calculate(items) decimal
    }
    class NoDiscount
    class PercentageDiscount
    class FixedAmountDiscount
    class BuyTwoGetOneFreeDiscount

    ShoppingCart o-- IDiscountStrategy : asks for the discount
    ShoppingCart *-- "many" CartItem
    IDiscountStrategy ..> CartItem : reads
    IDiscountStrategy <|.. NoDiscount
    IDiscountStrategy <|.. PercentageDiscount
    IDiscountStrategy <|.. FixedAmountDiscount
    IDiscountStrategy <|.. BuyTwoGetOneFreeDiscount
```

| Participant | Responsibility |
|---|---|
| `IDiscountStrategy` (strategy) | What every discount can do. |
| `PercentageDiscount`, `FixedAmountDiscount`, `BuyTwoGetOneFreeDiscount` (concrete strategies) | One rule each. They know nothing about the cart. |
| `NoDiscount` (concrete strategy) | The default. Takes nothing off. |
| `ShoppingCart` (context) | Holds the items and one strategy. Applies the rules every discount must follow. |
| `Program` (client) | Turns a promo code into a strategy and gives it to the cart. |

**Flow**

```mermaid
sequenceDiagram
    participant Program
    participant Cart as ShoppingCart
    participant Discount as PercentageDiscount (10%)

    Program->>Cart: ApplyDiscount(discount)
    Program->>Cart: Total
    Cart->>Discount: Calculate(items)
    Discount-->>Cart: 140
    Note over Cart: round to cents,<br/>never more than the subtotal
    Cart-->>Program: 1260
```

1. The client turns the promo code into a strategy.
2. The client gives it to the cart, which only stores it.
3. When someone reads `Total`, the cart asks the strategy for the discount.
4. The cart rounds the result and limits it to the subtotal.
5. A new code replaces the strategy. The cart and its items stay as they are.

**Design choices worth noting**

- **The cart never asks which strategy it has.** There is no `if (strategy is PercentageDiscount)`. A test with a discount that exists only in the tests proves it.
- **Common rules live in the cart.** Rounding and "never more than the subtotal" apply to every discount, so they are written once, and a new discount cannot forget them.
- **The two kinds of bad result are treated differently.** A 200 voucher on a cart of 150 is normal, so it is limited to 150. A negative discount is a programming mistake, so it throws.
- **`NoDiscount` instead of `null`.** The cart always has a strategy, so it needs no null check. This is known as the *Null Object* pattern.
- **Settings go in the constructor, the cart's items go in the method.** The percentage belongs to the strategy. The items differ per call.
- **The total is calculated when it is read.** Items added after the promo code are included automatically.
- **Strategies do not store anything about a cart**, so one object could safely be used by many carts.

**Testing** uses xUnit with hand-written fakes. 29 test cases (each `[InlineData]` row counts). The tests were also checked by putting 23 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Each discount, without a cart | Percentages up to 100, just below, at and above the minimum spend, free pieces for 1 to 6 items, products are not mixed, the same product on two lines, empty cart |
| Switching | A new cart has no discount, a new code replaces the old one, items added later count |
| Independence | The cart works unchanged with a discount that exists only in the tests |
| Rules for every discount | Never more than the subtotal, rounding of half a cent, a negative discount throws |
| Input rules | Null discount or item, invalid percentage, amount, price and quantity |

## 6. When to Use It

- There are **several ways to do the same thing**, and one is chosen at runtime.
- A class has a **growing `if` or `switch`** in which each branch is another way to calculate.
- You want to **test each rule alone**.
- New variants arrive often, and the class that uses them should not change.

Skip it when:

- There are **two simple variants that never change**. An `if` is easier to read.
- The variants differ **only in a value**. 10% and 20% off are one class with a parameter, not two classes.
- The strategy is **one short line** used in one place. Pass a function instead (see [Alternatives](#8-alternatives)).

**Common pitfalls**

1. **The context checks the type of its strategy**, which brings the `if` chain back.
2. **A class for every value**, such as `TenPercentDiscount` and `TwentyPercentDiscount`.
3. **Common rules copied into every strategy**, so one of them forgets to round.
4. **An interface shaped for one strategy**, such as `Calculate(decimal percent)`.
5. **A strategy that remembers data from the last call**, which breaks when it is shared.

## 7. Pros and Cons

**Pros**

- **A new discount is one new class** and one line in the `switch`. The cart does not change.
- **Each rule is small** and tested on its own.
- **Can be switched at runtime.**
- **No unused fields:** each strategy has only its own data.

**Cons**

- More classes to read than one method with an `if`.
- Someone still has to choose the right strategy.
- All strategies get the same input, even if some need less of it.

**Known limits**

- **One discount at a time.** Codes cannot be combined.
- **Promo codes are written in the code.** A real shop would load them, with their expiry dates, from a database.
- **There is no reason when a code gives nothing.** `WELCOME200` on a small cart simply returns 0. A real shop would tell the customer how much is missing.
- **The free piece is never a cheaper, different product.** `3FOR2` only looks at pieces of the same product and price.

## 8. Alternatives

| Approach | Difference |
|---|---|
| `if` / `switch` | Best for a few small variants that rarely change. |
| A function (`Func<...>`) | A strategy without a class. Good for short rules with no settings. A class is better when the rule needs a name, validation or tests. |
| State | Same structure. In State, the object **changes its own** behavior as its state changes, and states often know the next one. In Strategy, **someone outside** chooses, and strategies do not know each other. |
| Template Method | Varies steps through **inheritance**, fixed when the object is created. Strategy uses **composition** and can switch at runtime. |
| Bridge | Looks alike, but separates **two hierarchies** that both grow. Strategy swaps **one algorithm**. |
| Decorator | **Adds** behavior around an object. Strategy **replaces** the behavior inside it. |
| Abstract Factory | Creates objects that belong together. The objects it creates can be strategies. |

**You have already used this pattern.** In this repository, `ITaxPolicy` in the Abstract Factory example is a strategy. In .NET, sorting with your own rule is one too:

```csharp
names.Sort(StringComparer.OrdinalIgnoreCase);      // the comparer is the strategy
items.OrderBy(item => item.UnitPrice);             // here it is a function
```

## 9. Key Takeaways

- Put **what varies** (the rule) behind an interface, and keep **what stays the same** in the context.
- The context uses its strategy but never asks **which** one it is.
- Choosing a strategy and running it are **two separate jobs**.
- Rules for all strategies belong in the **context**, once.
- Different value: use a **parameter**. Different logic: use another **strategy**.
- For a very short rule, a **function** is enough.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Strategy](https://refactoring.guru/design-patterns/strategy)
- [Microsoft Learn: `IComparer<T>`](https://learn.microsoft.com/dotnet/api/system.collections.generic.icomparer-1)
- [Microsoft Learn: `Func<T, TResult>`](https://learn.microsoft.com/dotnet/api/system.func-2)
