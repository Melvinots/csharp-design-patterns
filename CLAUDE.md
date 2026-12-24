# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

A learning repository implementing the 23 GoF design patterns in C# / .NET 10. Each pattern is an independent console app with a realistic business scenario, tests, and a long-form README. The README is as much the deliverable as the code.

## Commands

Run from the repository root:

```bash
dotnet build CSharp-Design-Patterns.slnx
dotnet test CSharp-Design-Patterns.slnx                       # all tests
dotnet test Structural/Bridge/Bridge.Tests                    # one pattern
dotnet test Structural/Bridge/Bridge.Tests --filter "FullyQualifiedName~SmsChannelTests"   # one class or test
dotnet run --project Structural/Bridge/Bridge                 # run a demo
```

- Most demos end with `DemoConsole.WaitForExit()`, which blocks on Enter. Redirect stdin when running them non-interactively.
- **FactoryMethod** validates its Stripe/GCash options at startup. The committed `appsettings.json` holds empty values only; real ones come from user secrets or environment variables (e.g. `StripeClient__ApiKey`).

CI (`.github/workflows/dotnet-tests.yml`) does not use the solution: it finds every `*.csproj` to restore and every `*.Tests.csproj` to test, in Release on Ubuntu. A test project must therefore follow the `.Tests` naming.

## Structure

All 23 patterns are implemented. They live under `Creational/`, `Structural/` and `Behavioral/`, each with the same layout:

```text
<Category>/<Pattern>/
├── <Pattern>/          # console app: Program.cs is the demo, the rest is grouped in folders by role
├── <Pattern>.Tests/    # xUnit, references only ../<Pattern>/<Pattern>.csproj
└── README.md
```

Patterns never reference each other. The only shared code is `Shared/DemoConsole.cs` (titles, sections, tables, success/failure lines), which demos use for output. There is no `Directory.Build.props` or central package management, so each `.csproj` sets its own framework and package versions.

External systems (payment gateways, SMS, carriers) are simulated in code; no demo calls a real service.

## Changing a pattern

`Structural/Bridge` is a good complete example. Keep these in step with the code:

- **Pattern README**: numbered sections, in order: Intent, Problem, Real-World Scenario, Implementation (including a "Running" subsection), How It Works, When to Use It, Pros and Cons, Alternatives, Key Takeaways, then an unnumbered References. Its code snippets, expected output and test counts must match the code.
- **Root README**: the pattern table and the project structure tree.
- **`CSharp-Design-Patterns.slnx`**: the paths of both projects.

## Test conventions

- Tests that need a stand-in use hand-written fakes in a `Fakes/` folder. Moq is used only in the FactoryMethod tests.
- Code that formats or parses numbers is also tested under a comma-decimal culture through a `CultureScope` helper (see the Adapter and Bridge tests).
