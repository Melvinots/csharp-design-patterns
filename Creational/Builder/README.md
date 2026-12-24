# Builder Pattern

> A C# / .NET example of building a valid, immutable `EmailMessage` step by step, with all validation in one place.

## 1. Intent

Separate the *construction* of a complex object from its representation, so the same step-by-step process can produce a valid object without a constructor that takes a dozen parameters.

> **Note:** This project uses a **fluent builder**, the form most common in modern C#. The classic GoF version adds a *Director* and an abstract *Builder* interface with several concrete builders. See [Alternatives](#8-alternatives).

## 2. Problem

An email has required parts (at least one recipient, a subject, a body) and optional parts (Cc, Bcc, attachments, both text and HTML bodies). Creating it through a constructor gets awkward fast:

```csharp
var message = new EmailMessage(
    new[] { "customer@example.com" },
    new[] { "manager@example.com" },
    Array.Empty<string>(),
    "Order Confirmation",
    "Your order has been confirmed.",
    null,
    Array.Empty<EmailAttachment>());
```

- It is hard to tell which argument is which, and it is easy to swap two `string`s.
- Optional parts force `null` or empty placeholders.
- Validation rules end up scattered across callers, or buried in the constructor.
- The alternative, a mutable object with public setters, can be left half-built or changed after it was validated.

## 3. Real-World Scenario

An online store sends an order confirmation. Some emails go to one customer, some also copy a manager and blind-copy another address. Some have a plain-text body, an HTML body, or both. Some have an invoice attached, but the total attachment size must stay under 10 MB. The caller wants to write this in a readable way and never end up with an invalid email.

## 4. Implementation

**The product.** `EmailMessage` is immutable. Its constructor is `internal`, so the builder is the only way to create one outside the assembly:

```csharp
public class EmailMessage
{
    public IReadOnlyList<string> To { get; }
    public IReadOnlyList<string> Cc { get; }
    public IReadOnlyList<string> Bcc { get; }
    public string Subject { get; }
    public string? TextBody { get; }
    public string? HtmlBody { get; }
    public IReadOnlyList<EmailAttachment> Attachments { get; }

    internal EmailMessage(/* all parts */) { /* assign */ }
}
```

**The builder.** Each step stores a part and returns `this`, which is what makes the calls chainable. `Build()` validates everything and creates the product:

```csharp
public class EmailMessageBuilder
{
    private readonly List<string> _to = new();
    private readonly List<string> _cc = new();
    private readonly List<string> _bcc = new();
    private readonly List<EmailAttachment> _attachments = new();
    private string? _subject, _textBody, _htmlBody;

    public EmailMessageBuilder To(string recipient)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        _to.Add(recipient);
        return this;
    }

    // Cc, Bcc, WithSubject, WithTextBody, WithHtmlBody, AddAttachment follow the same shape

    public EmailMessage Build()
    {
        if (_to.Count == 0 && _cc.Count == 0 && _bcc.Count == 0)
            throw new InvalidOperationException("At least one recipient is required.");
        if (string.IsNullOrWhiteSpace(_subject))
            throw new InvalidOperationException("Subject is required.");
        if (string.IsNullOrWhiteSpace(_textBody) && string.IsNullOrWhiteSpace(_htmlBody))
            throw new InvalidOperationException("At least one body (text or HTML) is required.");
        if (_attachments.Sum(a => a.SizeBytes) > MaxTotalAttachmentBytes)
            throw new InvalidOperationException("The total size of attachments exceeds the maximum limit.");

        return new EmailMessage(
            _to.ToList().AsReadOnly(), _cc.ToList().AsReadOnly(), _bcc.ToList().AsReadOnly(),
            _subject, _textBody, _htmlBody, _attachments.ToList().AsReadOnly());
    }
}
```

**The client.** The call reads like a description of the email:

```csharp
var message = new EmailMessageBuilder()
    .To("customer@example.com")
    .To("another@example.com")
    .Cc("manager@example.com")
    .Bcc("boss@example.com")
    .WithSubject("Order Confirmation")
    .WithTextBody("Your order has been confirmed.")
    .WithHtmlBody("<p>Your order has been <strong>confirmed</strong>.</p>")
    .AddAttachment(new EmailAttachment("invoice.pdf", 2_000_000))
    .Build();
```

### Project Structure

```text
Builder/
├── Builder/                       # console app
│   ├── Builders/   EmailMessageBuilder
│   ├── Models/     EmailMessage, EmailAttachment
│   └── Program.cs
├── Builder.Tests/                 # xUnit tests
│   └── EmailMessageBuilderTests.cs
└── README.md
```

The demo console output helper (`DemoConsole`) comes from the `Shared` project referenced by `Builder.csproj`.

### Running

```bash
dotnet run --project Creational/Builder/Builder
dotnet test Creational/Builder/Builder.Tests
```

The demo waits for **Enter** at the end. It builds one email with every kind of part and prints it. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔════════════════════════════════════════════════════╗
║  Builder Pattern: Email Message Construction Demo  ║
╚════════════════════════════════════════════════════╝

▶ Building email...
────────────────────────────────────────
  To              : customer@example.com, another@example.com
  Cc              : manager@example.com
  Bcc             : boss@example.com
  Subject         : Order Confirmation
  Text Body       : Your order has been confirmed.
  Html Body       : <p>Your order has been <strong>confirmed</strong>.</p>
  Attachments     : invoice.pdf

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class EmailMessageBuilder {
        -List~string~ _to
        -List~string~ _cc
        -List~string~ _bcc
        -List~EmailAttachment~ _attachments
        +To(string) EmailMessageBuilder
        +Cc(string) EmailMessageBuilder
        +Bcc(string) EmailMessageBuilder
        +WithSubject(string) EmailMessageBuilder
        +WithTextBody(string) EmailMessageBuilder
        +WithHtmlBody(string) EmailMessageBuilder
        +AddAttachment(EmailAttachment) EmailMessageBuilder
        +Build() EmailMessage
    }
    class EmailMessage {
        +To IReadOnlyList~string~
        +Cc IReadOnlyList~string~
        +Bcc IReadOnlyList~string~
        +Subject string
        +TextBody string
        +HtmlBody string
        +Attachments IReadOnlyList~EmailAttachment~
    }
    class EmailAttachment {
        +FileName string
        +SizeBytes long
    }

    EmailMessageBuilder ..> EmailMessage : creates
    EmailMessage o-- EmailAttachment
```

| Participant | Responsibility |
|---|---|
| `EmailMessageBuilder` | Collects the parts through chainable steps, validates them, and creates the product. |
| `EmailMessage` | The finished, immutable product. It can only be created by the builder. |
| `EmailAttachment` | A small value object that validates itself (non-empty name, non-negative size). |
| Client (`Program.cs`) | Calls the steps it needs, then `Build()`. |

**Flow**

1. The client creates a builder and calls only the steps it needs, in any order.
2. Each step validates its own input where it can (for example, a blank recipient is rejected immediately) and returns the same builder.
3. `Build()` checks the rules that depend on the whole message: at least one recipient, a subject, at least one body, and total attachments within 10 MB.
4. If any rule fails, `Build()` throws `InvalidOperationException`. Otherwise it returns an `EmailMessage` made from **copies** of the builder's lists.

**Two design choices worth noting**

- **Validation lives in `Build()`.** The parts only make sense together, so no invalid `EmailMessage` can ever exist.
- **Copies on build.** Changing the builder after `Build()` doesn't affect a message that was already built. A test covers this.

**Testing** uses xUnit and covers:

| Scenario | Expected result |
|---|---|
| Valid message with Cc and an attachment | Message is built with the right parts. |
| HTML-only body | Message is built, and `TextBody` is `null`. |
| No recipient, empty subject, or empty body | `InvalidOperationException`. |
| Attachments totalling exactly 10 MB | Message is built. |
| Attachments one byte over 10 MB | `InvalidOperationException`. |
| Builder changed after `Build()` | The first message is unchanged. |

## 6. When to Use It

- The object has many optional parts, or a constructor with many parameters.
- Validation rules involve several parts together.
- The finished object should be immutable.
- You want call sites that read clearly without remembering argument order.

Skip it for objects with two or three simple fields, where a constructor or a C# `record` with `init` properties is clearer.

## 7. Pros and Cons

**Pros**

- **Readable:** each call names what it sets.
- **Always valid:** the product is only created after all rules pass.
- **Immutable products:** no half-built or later-modified objects.
- **Flexible:** optional parts are simply skipped.
- **One place for rules:** validation isn't spread across callers.

**Cons**

- A second class to write and keep in sync with the product.
- Missing required parts are caught at runtime in `Build()`, not at compile time.
- A builder instance is mutable and not thread-safe.
- Overkill for small objects.

## 8. Alternatives

| Approach | Difference |
|---|---|
| Constructor | Simple, but unreadable with many parameters or optional parts. |
| Object initializer / `init` properties | Concise and readable, but there is no single point to validate the whole object. |
| Optional / named parameters | Helps with optional values, but doesn't support repeated parts like multiple recipients or cross-field validation. |
| **Fluent Builder** (this project) | Chainable steps with validation at `Build()`. |
| Classic GoF Builder | Adds a Director and abstract builders so the same steps can produce different representations. |
| Factory Method / Abstract Factory | Decide *which* object to create. Builder decides *how to assemble* one complex object. |

## 9. Key Takeaways

- Use a builder when construction has many optional parts or rules.
- Return `this` from each step so calls chain.
- Validate in `Build()`, so an invalid object can never exist.
- Make the product immutable and copy the builder's state when building.
- Reach for a simpler tool, such as a constructor or `record`, when the object is small.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Builder](https://refactoring.guru/design-patterns/builder)
- [Microsoft Learn: Object and collection initializers](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/object-and-collection-initializers)
