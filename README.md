# C# Design Patterns

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)
![C#](https://img.shields.io/badge/C%23-latest-239120?logo=csharp)
![Progress](https://img.shields.io/badge/patterns-23%2F23-blue)
![.NET Tests](https://github.com/Melvinots/csharp-design-patterns/actions/workflows/dotnet-tests.yml/badge.svg)

A practical learning repository exploring the **23 Gang of Four (GoF) design patterns** using C# and .NET.

Each pattern includes a plain-language explanation, a real-world scenario, a runnable implementation, and guidance on when (and when not) to use it.

## Table of Contents

- [Goals](#goals)
- [Progress](#progress)
- [Patterns](#patterns)
- [Getting Started](#getting-started)
- [Project Structure](#project-structure)
- [How Each Pattern Is Documented](#how-each-pattern-is-documented)
- [References](#references)

## Goals

- Understand the **intent** behind each design pattern, not just its structure.
- Learn when and why a pattern is useful.
- Implement patterns using idiomatic C# and modern .NET features.
- Compare related patterns and understand their differences (e.g., Strategy vs. State, Decorator vs. Proxy).
- Avoid overengineering by recognizing when a pattern is unnecessary.

## Progress

| Status | Meaning |
|---|---|
| ⬜ | Not started |
| 🔄 | In progress |
| ✅ | Complete |

**Completed:** 23 / 23

## Patterns

### Creational

Patterns for flexible and reusable object creation.

| Pattern | Summary | Status |
|---|---|---|
| [Factory Method](Creational/FactoryMethod/README.md) | Let subclasses decide which object to instantiate | ✅ |
| [Abstract Factory](Creational/AbstractFactory/README.md) | Create families of related objects without specifying concrete classes | ✅ |
| [Builder](Creational/Builder/README.md) | Construct complex objects step by step | ✅ |
| [Prototype](Creational/Prototype/README.md) | Create new objects by cloning existing ones | ✅ |
| [Singleton](Creational/Singleton/README.md) | Ensure a class has only one instance and provide a shared access point | ✅ |

### Structural

Patterns for composing classes and objects into larger structures.

| Pattern | Summary | Status |
|---|---|---|
| [Adapter](Structural/Adapter/README.md) | Make incompatible interfaces work together | ✅ |
| [Bridge](Structural/Bridge/README.md) | Separate abstraction from implementation so both can vary | ✅ |
| [Composite](Structural/Composite/README.md) | Treat individual objects and groups uniformly in a tree | ✅ |
| [Decorator](Structural/Decorator/README.md) | Add behavior to objects dynamically by wrapping them | ✅ |
| [Facade](Structural/Facade/README.md) | Provide a simple interface to a complex subsystem | ✅ |
| [Flyweight](Structural/Flyweight/README.md) | Share common state to support large numbers of objects efficiently | ✅ |
| [Proxy](Structural/Proxy/README.md) | Control access to an object through a placeholder | ✅ |

### Behavioral

Patterns for communication and responsibility between objects.

| Pattern | Summary | Status |
|---|---|---|
| [Chain of Responsibility](Behavioral/ChainOfResponsibility/README.md) | Pass a request along a chain of handlers | ✅ |
| [Command](Behavioral/Command/README.md) | Encapsulate a request as an object | ✅ |
| [Interpreter](Behavioral/Interpreter/README.md) | Define a grammar and interpret sentences in it | ✅ |
| [Iterator](Behavioral/Iterator/README.md) | Traverse a collection without exposing its internals | ✅ |
| [Mediator](Behavioral/Mediator/README.md) | Centralize complex communication between objects | ✅ |
| [Memento](Behavioral/Memento/README.md) | Capture and restore an object's state | ✅ |
| [Observer](Behavioral/Observer/README.md) | Notify dependents automatically when state changes | ✅ |
| [State](Behavioral/State/README.md) | Change an object's behavior when its state changes | ✅ |
| [Strategy](Behavioral/Strategy/README.md) | Swap interchangeable algorithms at runtime | ✅ |
| [Template Method](Behavioral/TemplateMethod/README.md) | Define an algorithm's skeleton and let subclasses fill in steps | ✅ |
| [Visitor](Behavioral/Visitor/README.md) | Add operations to object structures without modifying them | ✅ |

## Getting Started

### Prerequisites

- [.NET SDK 10.0](https://dotnet.microsoft.com/download) or later
- An editor such as Visual Studio, VS Code (with the C# Dev Kit), or JetBrains Rider

### Clone and run

```bash
git clone https://github.com/Melvinots/CSharp-Design-Patterns.git
cd CSharp-Design-Patterns
```

Run a specific pattern from the repository root:

```bash
dotnet run --project Creational/FactoryMethod/FactoryMethod
```

Run its tests:

```bash
dotnet test Creational/FactoryMethod/FactoryMethod.Tests
```

Or open the solution in Visual Studio:

```text
CSharp-Design-Patterns.slnx
```

## Project Structure

Each pattern is an independent console application with its own README. Patterns that have unit tests also include a test project. Code shared by all patterns, such as the demo console helpers, lives in `Shared/`.

```text
CSharp-Design-Patterns/
├── Creational/
│   ├── FactoryMethod/
│   │   ├── FactoryMethod/          # console app
│   │   ├── FactoryMethod.Tests/    # xUnit + Moq tests
│   │   └── README.md
│   ├── AbstractFactory/
│   │   ├── AbstractFactory/        # console app
│   │   ├── AbstractFactory.Tests/  # xUnit tests
│   │   └── README.md
│   ├── Builder/
│   │   ├── Builder/                # console app
│   │   ├── Builder.Tests/          # xUnit tests
│   │   └── README.md
│   ├── Prototype/
│   │   ├── Prototype/              # console app
│   │   ├── Prototype.Tests/        # xUnit tests
│   │   └── README.md
│   └── Singleton/
│       ├── Singleton/              # console app
│       ├── Singleton.Tests/        # xUnit + Moq tests
│       └── README.md
├── Structural/
│   ├── Adapter/
│   │   ├── Adapter/                # console app
│   │   ├── Adapter.Tests/          # xUnit tests
│   │   └── README.md
│   ├── Decorator/
│   │   ├── Decorator/              # console app
│   │   ├── Decorator.Tests/        # xUnit tests
│   │   └── README.md
│   ├── Facade/
│   │   ├── Facade/                 # console app
│   │   ├── Facade.Tests/           # xUnit tests
│   │   └── README.md
│   ├── Proxy/
│   │   ├── Proxy/                  # console app
│   │   ├── Proxy.Tests/            # xUnit tests
│   │   └── README.md
│   ├── Composite/
│   │   ├── Composite/              # console app
│   │   ├── Composite.Tests/        # xUnit tests
│   │   └── README.md
│   ├── Bridge/
│   │   ├── Bridge/                 # console app
│   │   ├── Bridge.Tests/           # xUnit tests
│   │   └── README.md
│   └── Flyweight/
│       ├── Flyweight/              # console app
│       ├── Flyweight.Tests/        # xUnit tests
│       └── README.md
├── Behavioral/
│   ├── ChainOfResponsibility/
│   │   ├── ChainOfResponsibility/        # console app
│   │   ├── ChainOfResponsibility.Tests/  # xUnit tests
│   │   └── README.md
│   ├── Command/
│   │   ├── Command/                # console app
│   │   ├── Command.Tests/          # xUnit tests
│   │   └── README.md
│   ├── Interpreter/
│   │   ├── Interpreter/            # console app
│   │   ├── Interpreter.Tests/      # xUnit tests
│   │   └── README.md
│   ├── Iterator/
│   │   ├── Iterator/               # console app
│   │   ├── Iterator.Tests/         # xUnit tests
│   │   └── README.md
│   ├── Mediator/
│   │   ├── Mediator/               # console app
│   │   ├── Mediator.Tests/         # xUnit tests
│   │   └── README.md
│   ├── Memento/
│   │   ├── Memento/                # console app
│   │   ├── Memento.Tests/          # xUnit tests
│   │   └── README.md
│   ├── Observer/
│   │   ├── Observer/               # console app
│   │   ├── Observer.Tests/         # xUnit tests
│   │   └── README.md
│   ├── State/
│   │   ├── State/                  # console app
│   │   ├── State.Tests/            # xUnit tests
│   │   └── README.md
│   ├── Strategy/
│   │   ├── Strategy/               # console app
│   │   ├── Strategy.Tests/         # xUnit tests
│   │   └── README.md
│   ├── TemplateMethod/
│   │   ├── TemplateMethod/         # console app
│   │   ├── TemplateMethod.Tests/   # xUnit tests
│   │   └── README.md
│   └── Visitor/
│       ├── Visitor/                # console app
│       ├── Visitor.Tests/          # xUnit tests
│       └── README.md
├── Shared/                         # shared console helpers
└── CSharp-Design-Patterns.slnx
```

## How Each Pattern Is Documented

Every pattern's README follows the same structure:

1. **Intent**: what the pattern is for, in one or two sentences
2. **Problem**: the design issue it solves
3. **Real-world scenario**: a relatable example
4. **Implementation**: the C# code
5. **How it works**: a walkthrough of the participants and flow
6. **When to use it**: situations where it fits well
7. **Pros and cons**: advantages and trade-offs
8. **Alternatives**: related patterns or simpler approaches
9. **Key takeaways**: the points worth remembering

## Technologies

C# · .NET · Object-Oriented Programming · SOLID Principles · Dependency Injection · xUnit · Moq · Entity Framework Core · SQLite

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Design Patterns](https://refactoring.guru/design-patterns)
- [Microsoft Learn: .NET documentation](https://learn.microsoft.com/dotnet/)

## License

This project is licensed under the [MIT License](https://opensource.org/license/mit).

---

*Learning, implementing, and documenting one design pattern at a time.*
