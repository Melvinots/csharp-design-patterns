# Mediator Pattern

> A C# / .NET example of a checkout form in which the country, shipping, terms and button all influence each other, but none of them knows the others: each one reports to the form, and the form coordinates them.

## 1. Intent

Put the way a group of objects **works together** into one object, so that they do not have to refer to each other.

It works like an airport control tower. Pilots do not negotiate with each other about who lands first. Everyone talks to the tower.

> **Note:** Here the mediator interface is `IFormMediator`, and `CheckoutForm` is the concrete mediator. The controls (`Dropdown`, `Checkbox`, `Button`) are called *colleagues* in this pattern. The user interface is **simulated**: the controls are plain classes without a screen.

## 2. Problem

A checkout form has parts that depend on each other. The first version connects them directly:

```csharp
public class CountryDropdown(ShippingDropdown shipping, TotalLabel total, OrderButton button)
{
    public void Select(string country)
    {
        shipping.LoadOptionsFor(country);
        total.Update(...);
        button.IsEnabled = shipping.Selected != null && ...;
    }
}

public class ShippingDropdown(TotalLabel total, OrderButton button, TermsCheckbox terms) { /* ... */ }
public class TermsCheckbox(ShippingDropdown shipping, OrderButton button) { /* ... */ }
```

- **Everyone knows everyone.** With 4 controls there can be 12 connections, and with 10 there can be 90.
- **No control can be reused.** `CountryDropdown` only works on this form.
- **Rules are repeated.** "When is the button enabled?" is answered in three classes, and one day they disagree.
- **Circles appear:** shipping needs terms, and terms needs shipping.

| Change request | Without a mediator |
|---|---|
| Add a gift wrap checkbox | Edit the total, the button and more |
| Use the dropdown on another form | Impossible without its neighbors |
| "When can the customer order?" | Search all controls |

## 3. Real-World Scenario

An online store has this checkout form:

| When the customer... | ...then |
|---|---|
| selects a country | The shipping options change. A selected option stays if it also exists there. |
| selects a shipping option | The total changes. |
| accepts the terms | The button may become active. |
| clicks **Place order** | The order is created, and the button is switched off. |

The button is active only with a shipping option **and** accepted terms.

## 4. Implementation

**The mediator interface.** The only thing a control knows:

```csharp
public interface IFormMediator
{
    void OnChanged(FormControl control);
}
```

**The colleagues.** They do their own job and report. They do not know what happens next:

```csharp
public abstract class FormControl
{
    private readonly IFormMediator _mediator;

    // ...the constructor stores the mediator

    protected void ReportChange() => _mediator.OnChanged(this);
}

public sealed class Checkbox(IFormMediator mediator) : FormControl(mediator)
{
    public bool IsChecked { get; private set; }

    public void Toggle()
    {
        IsChecked = !IsChecked;
        ReportChange();
    }
}
```

**The concrete mediator.** All rules about the form are in one class:

```csharp
public sealed class CheckoutForm : IFormMediator
{
    public Dropdown Country { get; }
    public Dropdown Shipping { get; }
    public Checkbox AcceptTerms { get; }
    public Button PlaceOrder { get; }

    void IFormMediator.OnChanged(FormControl control)
    {
        if (control == Country)
            Shipping.SetOptions(ShippingFees[Country.Selected!].Keys);

        if (control == PlaceOrder)
            Order = new PlacedOrder(Country.Selected!, Shipping.Selected!, _subtotal + FindShippingFee()!.Value);

        Refresh();
    }

    private void Refresh()
    {
        var shippingFee = FindShippingFee();

        TotalText = shippingFee is null
            ? $"{Format(_subtotal)} + shipping"
            : Format(_subtotal + shippingFee.Value);

        PlaceOrder.IsEnabled = shippingFee is not null && AcceptTerms.IsChecked && Order is null;
    }
}
```

"When can the customer order?" is now **one line**.

### Project Structure

```text
Mediator/
├── Mediator/                          # console app
│   ├── Controls/        IFormMediator, FormControl, Dropdown, Checkbox, Button
│   ├── Checkout/        CheckoutForm, PlacedOrder
│   └── Program.cs
├── Mediator.Tests/                    # xUnit tests, hand-written fakes (no mocking library)
│   ├── Controls/        ControlTests
│   ├── Checkout/        CheckoutFormTests
│   └── Fakes/           FakeMediator, CultureScope
└── README.md
```

`Controls/` never refers to `Checkout/`, so the controls could be used on any form. `Mediator` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/Mediator/Mediator
dotnet test Behavioral/Mediator/Mediator.Tests
```

The demo waits for **Enter** at the end. A customer fills in the form, changes the country, and orders. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═════════════════════════════════════╗
║  Mediator Pattern: A Checkout Form  ║
╚═════════════════════════════════════╝

▶ The customer fills in the form
────────────────────────────────────────
  ✔  The form opens
  Shipping        : (nothing selected)
  Shipping options:
  Total           : 1000.00 + shipping
  Place order     : Disabled

  ✔  Selects the Philippines
  Shipping        : (nothing selected)
  Shipping options: Standard, Express
  Total           : 1000.00 + shipping
  Place order     : Disabled

  ✔  Selects Express
  Shipping        : Express
  Shipping options: Standard, Express
  Total           : 1250.00
  Place order     : Disabled

  ✔  Accepts the terms
  Shipping        : Express
  Shipping options: Standard, Express
  Total           : 1250.00
  Place order     : Enabled

▶ One change affects the whole form
────────────────────────────────────────
  ✔  Changes the country to Germany
  Shipping        : (nothing selected)
  Shipping options: Standard
  Total           : 1000.00 + shipping
  Place order     : Disabled

  ℹ  There is no Express to Germany, so the selection, the total and the button changed too.

  ✔  Selects Standard
  Shipping        : Standard
  Shipping options: Standard
  Total           : 1500.00
  Place order     : Enabled

  ✔  Clicks Place order
  Shipping        : Standard
  Shipping options: Standard
  Total           : 1500.00
  Place order     : Disabled

  Order placed    : Germany, Standard

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class IFormMediator {
        <<interface>>
        +OnChanged(control)
    }
    class FormControl {
        <<abstract>>
        -IFormMediator _mediator
        #ReportChange()
    }
    class Dropdown {
        +Options string[]
        +Selected string
        +Select(option)
        +SetOptions(options)
    }
    class Checkbox {
        +IsChecked bool
        +Toggle()
    }
    class Button {
        +IsEnabled bool
        +Click()
    }
    class CheckoutForm {
        +Country Dropdown
        +Shipping Dropdown
        +AcceptTerms Checkbox
        +PlaceOrder Button
        +TotalText string
        +Order PlacedOrder
        -Refresh()
    }

    FormControl --> IFormMediator : reports to
    FormControl <|-- Dropdown
    FormControl <|-- Checkbox
    FormControl <|-- Button
    IFormMediator <|.. CheckoutForm
    CheckoutForm *-- Dropdown
    CheckoutForm *-- Checkbox
    CheckoutForm *-- Button
```

There is no line between `Dropdown`, `Checkbox` and `Button`. That is the pattern.

| Participant | Responsibility |
|---|---|
| `IFormMediator` (mediator) | Lets controls report without knowing to whom. |
| `CheckoutForm` (concrete mediator) | Knows all controls and every rule between them. |
| `FormControl` (colleague) | Holds the connection to the mediator. |
| `Dropdown`, `Checkbox`, `Button` (concrete colleagues) | Look after their own state. |
| `Program` | Plays the customer. |

**Flow** (changing the country)

```mermaid
sequenceDiagram
    participant Customer
    participant Country as Country (Dropdown)
    participant Form as CheckoutForm
    participant Shipping as Shipping (Dropdown)
    participant Button as PlaceOrder (Button)

    Customer->>Country: Select("Germany")
    Country->>Form: OnChanged(this)
    Form->>Shipping: SetOptions("Standard")
    Note over Shipping: "Express" is gone,<br/>so nothing is selected
    Form->>Form: work out the total
    Form->>Button: IsEnabled = false
```

**Design choices worth noting**

- **Controls report *that* something changed, not what to do about it.** A checkbox does not know that a button depends on it.
- **The controls know nothing about checkout.** `Country` and `Shipping` are two objects of the same class. Their meaning comes from the form.
- **`SetOptions` does not report back.** Methods for the *user* (`Select`) report; methods for the *mediator* (`SetOptions`) do not. Otherwise the two could call each other forever.
- **`Refresh` works everything out again** after each change. That is simpler and safer than updating only the affected parts, and cheap for a small form.
- **`OnChanged` is implemented explicitly** (`void IFormMediator.OnChanged`). Code that uses a `CheckoutForm` does not see the method, so only controls call it.
- **The button protects itself too.** Clicking a disabled button throws, so an order can never be placed twice.

**Testing** uses xUnit with hand-written fakes. 17 test cases (each `[InlineData]` row counts). The tests were also checked by putting 21 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Controls, without a form | Each reports itself, invalid actions report nothing, new options keep or clear the selection, no report from `SetOptions` |
| Form | Options per country, the total, changing the country with and without the selected option |
| Button | Needs shipping and terms in any order, places the order exactly once |
| Other rules | Same total text in every culture, subtotal must be positive |

## 6. When to Use It

- Several objects **influence each other** in ways that are hard to follow.
- You want to **reuse** the objects somewhere else, but they depend on their neighbors.
- The rules **between** objects change more often than the objects.

Typical examples: forms and dialogs, chat rooms, air traffic control, a game coordinating its players.

Skip it when:

- **Two objects** talk to each other in a simple way.
- News only goes **one way**. Use **Observer** or an event.
- The "mediator" would only pass calls on without any rules of its own.

**Common pitfalls**

1. **A mediator that does everything** (a "god object"). It should coordinate, not take over the work of the controls. Split it if it grows.
2. **Endless loops**, when changes made by the mediator are reported back to it.
3. **Colleagues that still know each other** "just for this one case".
4. **Colleagues that know the concrete mediator** instead of the interface.

## 7. Pros and Cons

**Pros**

- **All rules between the objects are in one place.**
- **The controls are independent and reusable.**
- **Fewer connections:** each control has one, to the mediator.
- **A new rule changes one class.**

**Cons**

- The mediator knows a lot and can become large.
- The path is indirect: to see what a click does, you must look into the mediator.
- The mediator itself can hardly be reused.

**Known limits**

- **Countries and fees are in the code.** A real shop would load them.
- **After ordering, the customer can still change the form.** The placed order does not change, but the total on the form does.
- **There is no real user interface.**
- **Not thread-safe.**

## 8. Alternatives

| Approach | Difference |
|---|---|
| Direct references | Fine for two or three objects with simple rules. |
| Observer | See below. |
| Facade | Gives **outsiders** a simple entrance to a group of services, which do not know the facade. A mediator coordinates objects **inside** a group, and they report to it. |
| Command | Turns one request into an object. A button could create a command, which the mediator runs. |
| Data binding (WPF, MAUI, Blazor) | The framework updates the screen when data changes. The view model behind it is often a mediator. |

**Mediator or Observer?** Compare this project with the Observer example in this repository:

| | Observer (`OrderTracker`) | Mediator (`CheckoutForm`) |
|---|---|---|
| Direction | One way: from the subject to the observers | Both ways: controls report, the form instructs them |
| Does the center know the others? | No, only an interface | Yes, every one of them |
| Where are the rules? | Spread over the observers | All in the mediator |
| Question | "Who wants to know?" | "What must happen now?" |

**About the MediatR library:** despite its name, it mostly sends a request object to the one handler registered for it. That is closer to the **Command** pattern. It shares the basic idea that sender and receiver do not know each other.

## 9. Key Takeaways

- Objects report to **one center** instead of to each other.
- The **rules between** objects live in the mediator. Their **own state** stays with them.
- Colleagues know only an **interface**.
- Changes made **by** the mediator should not be reported back **to** it.
- Watch the **size** of the mediator.
- Observer **announces**. Mediator **coordinates**.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Mediator](https://refactoring.guru/design-patterns/mediator)
- [Microsoft Learn: Explicit interface implementation](https://learn.microsoft.com/dotnet/csharp/programming-guide/interfaces/explicit-interface-implementation)
