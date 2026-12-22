# Bridge Pattern

> A C# / .NET example of sending the same customer notifications by email, SMS, push and Slack, by splitting *what is said* from *how it is delivered* into two hierarchies joined by composition, so a new message type or a new channel never multiplies classes.

## 1. Intent

Decouple an abstraction from its implementation, so the two can **vary independently**.

> **Note:** Here the abstraction is `Notification` (with three refined abstractions: `OrderShipped`, `PaymentFailed`, `Promo`) and the implementor is `INotificationChannel` (with `EmailChannel`, `SmsChannel`, `PushChannel`, `SlackChannel`). The notification *holds* a channel and delegates delivery to it. That reference is the "bridge". Delivery is **simulated**: channels record what they would send instead of calling a real service.

## 2. Problem

A shop sends customers three kinds of message over three channels. Each combination is its own class, nine in total:

```csharp
public class OrderShippedSms : Notification
{
    public override void Send(string to)
    {
        var text = $"Order #{_orderId} has shipped: Your order left our warehouse with {_carrier}.";
        if (text.Length > 160) text = text[..160];           // SMS rule, copied into this class
        SmsGateway.Send(to, text);
    }
}

public class PaymentFailedSms : Notification                 // same channel, other message: the SMS rule is missing
{
    public override void Send(string to)
    {
        var text = $"Payment failed for order #{_orderId}: We could not charge {_amount:F2}. ...";
        SmsGateway.Send(to, text);
    }
}
```

- **Classes multiply as N x M.** Today 3 x 3 = 9. A Slack channel adds 3 classes, a "Delivery delayed" message adds 4, and 5 channels with 10 messages would be 50.
- **Channel rules are copied into every message type**, and copies drift apart. The SMS length limit is already missing in one of the two SMS classes above.
- **Wording is copied into every channel.** Changing "Payment failed" means editing every class for that message.
- **Every caller repeats a `switch` on the channel**, once per message type.
- **The suggested fixes do not help.** One class with a `switch` on the channel mixes every channel into one place. An extra layer (`EmailNotification : Notification`) only moves the problem: there is still one class per combination.

| Change request | Without a bridge |
|---|---|
| A Slack channel arrives | One new class per message type, plus every caller's `switch` |
| A new message type arrives | One new class per channel |
| The SMS provider changes its rules | Edit every SMS class (and find the one that forgot the rule) |
| Customers choose a channel at runtime | A `switch` on the channel in every caller |
| Test the wording, or the SMS cut, on its own | Impossible: wording and delivery live in the same class |

## 3. Real-World Scenario

An online store notifies customers when an order ships, when a payment fails, and when there is a promotion. Each customer has a preferred channel, chosen at runtime. Legal reviews the wording of the messages. QA wants to test the wording without sending anything, and to test the SMS length rule without any message type. Slack comes next quarter, and a new message type arrives most sprints.

## 4. Implementation

**The message.** A channel-neutral record that both sides share. Neither side knows anything else about the other:

```csharp
public sealed record Message
{
    public string Title { get; }
    public string Body { get; }

    public Message(string title, string body)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title cannot be blank.", nameof(title));
        if (string.IsNullOrWhiteSpace(body)) throw new ArgumentException("Body cannot be blank.", nameof(body));

        Title = title;
        Body = body;
    }
}
```

**The abstraction (what is said).** A notification builds its message and hands it to the channel. It never checks which channel it has:

```csharp
public abstract class Notification
{
    private readonly INotificationChannel _channel;                 // the bridge

    protected Notification(INotificationChannel channel)
        => _channel = channel ?? throw new ArgumentNullException(nameof(channel));

    protected abstract Message BuildMessage();

    public async Task SendAsync(string recipient, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        ct.ThrowIfCancellationRequested();

        await _channel.SendAsync(recipient, BuildMessage(), ct);
    }
}

public sealed class OrderShipped(int orderId, string carrier, INotificationChannel channel) : Notification(channel)
{
    protected override Message BuildMessage() => new(
        title: $"Order #{orderId} has shipped",
        body: $"Your order left our warehouse with {carrier}.");
}
```

**The implementor (how it is delivered).** A channel renders a message its own way and applies its own rules. It knows nothing about order ids, amounts or promo codes:

```csharp
public interface INotificationChannel
{
    Task SendAsync(string recipient, Message message, CancellationToken ct = default);
}

public sealed class SmsChannel(IChannelDeliverySink sink) : SimulatedChannel(sink)
{
    protected override ChannelDelivery CreateDelivery(string recipient, Message message)
        => new(recipient, Title: null, Body: Truncate($"{message.Title}: {message.Body}", 160));   // an SMS has no title
}
```

| Channel | What it does with a `Message` |
|---|---|
| Email | Title is the subject. Body is HTML-encoded inside `<p>...</p>`. |
| SMS | `"{Title}: {Body}"`, at most 160 characters. A longer text is cut to 159 plus `…`. |
| Push | Title unchanged. Body at most 100 characters (same cut rule). |
| Slack | `*Title*`, a new line, then the body. `&`, `<` and `>` are escaped. |

**Choosing a channel.** In one place, at runtime. Nothing below this line knows which channel it got:

```csharp
INotificationChannel channel = customer.PreferredChannel switch
{
    "Email" => new EmailChannel(sink),
    "SMS" => new SmsChannel(sink),
    "Push" => new PushChannel(sink),
    "Slack" => new SlackChannel(sink),
    _ => throw new InvalidOperationException("Unsupported channel.")
};

await new OrderShipped(1001, "DHL", channel).SendAsync(customer.Recipient);
```

**Adding a channel (Slack).** This was done as a separate last step, to prove the claim. Adding `SlackChannel` touched **4 files**, and **no notification or existing channel was edited**:

| File | Change |
|---|---|
| `Bridge/Channels/SlackChannel.cs` | New: the channel |
| `Bridge.Tests/Channels/SlackChannelTests.cs` | New: how Slack renders a message |
| `Bridge/Program.cs` | 2 lines: one more customer, one more `case` in the channel `switch` |
| `Bridge.Tests/TestData.cs` | 1 line: the channel joins the shared list |

That one `TestData` line also added 8 test cases for free: Slack with each of the 3 notifications, and the 5 rules every channel must obey.

### Project Structure

```text
Bridge/
├── Bridge/                            # console app
│   ├── Models/          Message
│   ├── Notifications/   Notification, OrderShipped, PaymentFailed, Promo        (what is said)
│   ├── Channels/        INotificationChannel, SimulatedChannel,
│   │                    EmailChannel, SmsChannel, PushChannel, SlackChannel     (how it is delivered)
│   ├── Delivery/        ChannelDelivery, IChannelDeliverySink, InMemoryDeliverySink
│   └── Program.cs
├── Bridge.Tests/                      # xUnit tests, hand-written fakes (no mocking library)
│   ├── Models/          MessageTests
│   ├── Notifications/   NotificationTests
│   ├── Channels/        EmailChannelTests, SmsChannelTests, PushChannelTests, SlackChannelTests, ChannelContractTests
│   ├── Fakes/           FakeChannel, CultureScope
│   ├── CompatibilityTests, TestData, TextChecks
└── README.md
```

The two folders `Notifications/` and `Channels/` are the two hierarchies of the pattern. `Delivery/` holds what the simulated channels "send": a delivery record and the sink that collects it, so tests can read exactly what each channel would put on the wire. `Bridge` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Structural/Bridge/Bridge
dotnet test Structural/Bridge/Bridge.Tests
```

The demo waits for **Enter** at the end. Each customer's channel is picked at runtime, and the same three notifications go through it. The last section sends a promo whose code contains `<script>`, to show that email encodes it. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═════════════════════════════════════════════════╗
║  Bridge Pattern: Notifications Across Channels  ║
╚═════════════════════════════════════════════════╝

▶ Alice (Email)
────────────────────────────────────────
  Recipient       : alice@example.com
  Title           : Order #1001 has shipped
  Body            : <p>Your order left our warehouse with DHL.</p>

  Recipient       : alice@example.com
  Title           : Payment failed for order #1002
  Body            : <p>We could not charge 1250.50. Please update your payment method.</p>

  Recipient       : alice@example.com
  Title           : 20% off your next order
  Body            : <p>Use code SAVE20 at checkout.</p>

▶ Bob (SMS)
────────────────────────────────────────
  Recipient       : +639171234567
  Title           : (part of the body)
  Body            : Order #1001 has shipped: Your order left our warehouse with DHL.

  Recipient       : +639171234567
  Title           : (part of the body)
  Body            : Payment failed for order #1002: We could not charge 1250.50. Please update your payment method.

  Recipient       : +639171234567
  Title           : (part of the body)
  Body            : 20% off your next order: Use code SAVE20 at checkout.

▶ Charlie (Push)
────────────────────────────────────────
  Recipient       : device-123
  Title           : Order #1001 has shipped
  Body            : Your order left our warehouse with DHL.

  Recipient       : device-123
  Title           : Payment failed for order #1002
  Body            : We could not charge 1250.50. Please update your payment method.

  Recipient       : device-123
  Title           : 20% off your next order
  Body            : Use code SAVE20 at checkout.

▶ Dana (Slack)
────────────────────────────────────────
  Recipient       : #orders
  Title           : (part of the body)
  Body            : *Order #1001 has shipped*
Your order left our warehouse with DHL.

  Recipient       : #orders
  Title           : (part of the body)
  Body            : *Payment failed for order #1002*
We could not charge 1250.50. Please update your payment method.

  Recipient       : #orders
  Title           : (part of the body)
  Body            : *20% off your next order*
Use code SAVE20 at checkout.

▶ HTML in the body: email encodes it
────────────────────────────────────────
  Recipient       : security@example.com
  Title           : 10% off your next order
  Body            : <p>Use code &lt;script&gt;alert(&#39;hello&#39;)&lt;/script&gt; at checkout.</p>


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class Notification {
        <<abstract>>
        -INotificationChannel _channel
        #BuildMessage() Message
        +SendAsync(recipient, ct)
    }
    class OrderShipped
    class PaymentFailed
    class Promo
    class Message {
        +Title string
        +Body string
    }
    class INotificationChannel {
        <<interface>>
        +SendAsync(recipient, message, ct)
    }
    class SimulatedChannel {
        <<abstract>>
        #CreateDelivery(recipient, message) ChannelDelivery
    }
    class EmailChannel
    class SmsChannel
    class PushChannel
    class SlackChannel

    Notification <|-- OrderShipped
    Notification <|-- PaymentFailed
    Notification <|-- Promo
    Notification o-- INotificationChannel : bridge
    Notification ..> Message : builds
    INotificationChannel ..> Message : renders
    INotificationChannel <|.. SimulatedChannel
    SimulatedChannel <|-- EmailChannel
    SimulatedChannel <|-- SmsChannel
    SimulatedChannel <|-- PushChannel
    SimulatedChannel <|-- SlackChannel
```

| Participant | Responsibility |
|---|---|
| `Notification` (abstraction) | Decides **what** is said. Holds a channel and hands the message to it. Never checks which channel it is. |
| `OrderShipped`, `PaymentFailed`, `Promo` (refined abstractions) | Build one specific message. Know nothing about channels. |
| `INotificationChannel` (implementor) | The only thing notifications know about delivery. |
| `EmailChannel`, `SmsChannel`, `PushChannel`, `SlackChannel` | Decide **how** a message looks and what limits apply on their channel. Know nothing about order ids or amounts. |
| `SimulatedChannel` | Shared plumbing: validation, cancellation, recording. A subclass only renders. |
| `Message` | The channel-neutral content both sides share. |
| `Program` (client) | Picks the channel at runtime, in one place, and sends. |

**Flow**

1. The client picks a channel for the customer and creates a notification with it: `new OrderShipped(1001, "DHL", channel)`.
2. The client calls `SendAsync(recipient)`. The notification validates the recipient and the cancellation token.
3. The notification builds its channel-neutral `Message` (title and body).
4. The notification hands the message to its channel. It does not know, and never asks, which channel that is.
5. The channel renders the message its own way (HTML, one 160-character text, a bold title...), applies its own limits, and records the delivery.
6. A bad recipient or a cancelled token comes back as a faulted or cancelled `Task`, never as a synchronous throw.

**Design choices worth noting**

- **Two hierarchies, one reference.** `Notification` owns the "what" and `INotificationChannel` owns the "how". Adding a message type adds one class. Adding a channel adds one class. The number of classes is N + M, not N x M.
- **The abstraction never checks the implementor's type.** There is no `is SmsChannel` anywhere. That is what keeps every notification compatible with every channel, including channels that do not exist yet. A test with a channel written only for tests proves it.
- **Each rule lives on one side only.** Wording belongs to the notification. Limits, encoding and layout belong to the channel.
- **The shared type is deliberately small.** `Message` is just a title and a body. If channels needed more (buttons, attachments), that is a decision about the interface, made once.
- **Encoding is per channel.** Email encodes the body as HTML. SMS and push leave HTML untouched (they are plain text). Slack escapes `&`, `<` and `>` instead, because Slack reads `<...>` as links and mentions, and an unescaped `<!channel>` in a promo code could notify a whole workspace.
- **Truncation never splits an emoji.** An emoji is two UTF-16 characters. If the cut would fall between them, one more character is dropped, so the result can be one character short of the limit but is never broken.
- **The amount is formatted with the invariant culture.** The customer-facing text must not change with the server's regional settings (`1250.50`, never `1250,50`).
- **Failures are faulted tasks, not synchronous throws.** Both `Notification.SendAsync` and the channel's `SendAsync` are `async`, so a fan-out such as `recipients.Select(r => notification.SendAsync(r))` cannot blow up half way through building its list of tasks.
- **Delivery is observable.** Simulated channels write to a sink, so a test reads the exact recipient, title and body without capturing the console.
- **The test lists live in one place.** `TestData` lists the channels and the notifications. Every combination test and every channel-contract test runs against those lists, so a new channel is one new line.

**Testing** uses xUnit with hand-written fakes. 73 test cases (each `[InlineData]` or `[MemberData]` row counts). Every rule below was mutation-checked: 38 defects were put back into the code, one at a time, and each turned a test red.

| Area | Scenarios covered |
|---|---|
| Message | Keeps title and body, blank or null title and body rejected |
| Notifications | Exact wording of each message type, amount always shows two decimals with a point even on a comma-decimal culture, token forwarded to the channel, null channel, blank and null recipient, bad input returns a faulted `Task` (no synchronous throw), cancelled token sends nothing |
| Email | Title is the subject and is not encoded, body is HTML-encoded inside `<p>`, a long body is not truncated |
| SMS | Title and body in one text, the 160 boundary (160 stays, 161 becomes 160 ending in `…`), an emoji is never cut in half, HTML untouched |
| Push | Title and body separate, the 100 boundary, a long title is kept, an emoji is never cut in half, HTML untouched |
| Slack | Bold title, new line, body, `&` `<` `>` escaped so content cannot mention the workspace, a long body is not truncated |
| Every channel | Blank and null recipient, null message, cancelled token, faulted `Task` instead of a synchronous throw, null sink. Runs against every channel in `TestData`. |
| Every combination | Each notification with each channel (data-driven, no class per combination), and a test-only channel that works with every notification unchanged |

## 6. When to Use It

- **Two dimensions vary independently**: message and channel, shape and renderer, report and export format, UI and platform.
- A class hierarchy is **multiplying** (`OrderShippedEmail`, `OrderShippedSms`, `PromoEmail`, ...).
- The implementation must be **chosen or switched at runtime**.
- You want to **test or change one side without the other**.

Skip it when:

- **Only one dimension varies.** A single hierarchy is simpler.
- The second dimension is **fixed and will stay fixed** (YAGNI).
- You only need to swap **one algorithm** inside a class. That is a **Strategy**.
- You must make an **existing, incompatible class** fit an interface. That is an **Adapter**.

**Common pitfalls**

1. **The abstraction checks the implementor's type** (`if (channel is SmsChannel)`), which brings back the N x M problem.
2. **A leaky implementor interface**, for example `SendSms(...)` on the interface the notifications use.
3. **Rules on the wrong side**: channel limits inside a notification, or wording inside a channel.
4. **Bridging too early**, with one channel and no sign of a second.
5. **Culture-dependent text**, so the same message reads differently on different servers.
6. **Encoding everywhere or nowhere.** Encode per channel: HTML for email, escaping for Slack, nothing for SMS and push.
7. **`async` methods that throw synchronously** for bad input.

## 7. Pros and Cons

**Pros**

- **N + M classes, not N x M:** a new message or a new channel is one class.
- **Runtime choice:** the channel is picked per customer, per call.
- **Each side is testable alone:** wording without a channel, a channel without a message type.
- **Rules live in one place:** the SMS limit exists once, not once per message.
- **Open for extension:** adding Slack changed no notification and no existing channel.

**Cons**

- Extra indirection: an interface and a reference to follow when reading the code.
- Finding the right split takes up-front design. A wrong split is hard to undo.
- The implementor interface can only offer what **every** channel can do. Channel-specific features (buttons, attachments) need extra design.
- Overkill when only one dimension varies.

**Known limits**

- **Channels are simulated.** There is no network, retry, rate limit or delivery failure. A real channel needs error handling, and its `await` replaces the placeholder here.
- **Notifications do not validate their own inputs.** A blank carrier or code, a percent outside 0 to 100, or a negative amount still produce a message (for example "250% off"). Validate where those values come from.
- **The amount has no currency symbol.** `PaymentFailed` prints `1250.50` only.
- **English wording only.** There is no localisation.
- **Truncation counts UTF-16 characters.** A real SMS limit depends on the alphabet (for example 70 characters for non-Latin text), which is not modelled.
- **A title with line breaks** would be a header-injection risk in a real email channel. The titles here come from fixed templates, but a real channel should sanitise.
- **Slack:** only `&`, `<` and `>` are escaped, no length limit is enforced, and the recipient is any non-blank text (it is not checked to be a channel).
- **No fallback between channels.** "If SMS fails, try email" is a separate concern.
- **The demo prints Slack's new line as a real line break**, so its second line is not indented.

## 8. Alternatives

| Approach | Difference |
|---|---|
| One class per combination | Fine for 1 x 1. Becomes N x M as soon as either side grows. |
| One class with a `switch` on the channel | Mixes every channel into one class. Every change edits it. |
| An intermediate layer (`EmailNotification : Notification`) | Moves the problem. There is still one class per combination. |
| Strategy | Swaps **one algorithm** inside a class. Bridge splits **two hierarchies** designed to grow independently. The structure looks alike, the intent differs. |
| Adapter | Makes an **existing, incompatible** class fit an interface, after the fact. Bridge is designed up front. |
| Decorator | Adds behavior around **one** object with the **same** interface. |
| Abstract Factory | Creates families of related objects. It can build the channel that a notification is bridged to. |

> **Adapter fits things together after the fact. Bridge separates them up front.**

## 9. Key Takeaways

- Use a bridge when **two things vary independently** and a single hierarchy would multiply (N x M).
- Put "what" in the abstraction and "how" in the implementor, and connect them with a **reference**, not inheritance.
- The abstraction must **never check the implementor's type**.
- Keep each rule on **one** side only: wording with the notification, limits and encoding with the channel.
- Make the shared type small, and encode **per channel**.
- Keep formatting culture-independent, and let `async` methods report bad input through the `Task`.
- A good test of the design: adding a channel should not edit a single notification.
- **Adapter translates. Decorator adds. Facade simplifies. Proxy guards. Composite nests. Bridge splits.**

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Bridge](https://refactoring.guru/design-patterns/bridge)
- [Microsoft Learn: `WebUtility.HtmlEncode`](https://learn.microsoft.com/dotnet/api/system.net.webutility.htmlencode)
- [Microsoft Learn: `CultureInfo.InvariantCulture`](https://learn.microsoft.com/dotnet/api/system.globalization.cultureinfo.invariantculture)
