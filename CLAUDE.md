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
- **Singleton** is a hosted service that runs until Ctrl+C, and uses EF Core migrations with SQLite. It finds `appsettings.json` and `productcatalog.db` through the working directory, which `RunWorkingDirectory` in its `.csproj` sets for `dotnet run`; starting the built executable from another folder fails. The database is git-ignored and is created, migrated and seeded on the first run.
- **FactoryMethod** validates its Stripe/GCash options at startup. The committed `appsettings.json` holds empty values only; real ones come from user secrets or environment variables (e.g. `StripeClient__ApiKey`).

CI (`.github/workflows/dotnet-tests.yml`) does not use the solution: it finds every `*.csproj` to restore and every `*.Tests.csproj` to test, in Release on Ubuntu. A test project must therefore follow the `.Tests` naming.

## Structure

Patterns live under `Creational/`, `Structural/` and `Behavioral/`, in one of two states:

- **Not started**: a placeholder with `<Pattern>.csproj` and a "Hello, World!" `Program.cs` directly in `<Category>/<Pattern>/`.
- **Implemented**:

  ```text
  <Category>/<Pattern>/
  ├── <Pattern>/          # console app: Program.cs is the demo, the rest is grouped in folders by role
  ├── <Pattern>.Tests/    # xUnit, references only ../<Pattern>/<Pattern>.csproj
  └── README.md
  ```

Patterns never reference each other. The only shared code is `Shared/DemoConsole.cs` (titles, sections, tables, success/failure lines), which demos use for output. There is no `Directory.Build.props` or central package management, so each `.csproj` sets its own framework and package versions.

External systems (payment gateways, SMS, carriers) are simulated in code; no demo calls a real service.

## Implementing a pattern

`Structural/Bridge` is the most recent complete example. The commits that add a pattern touch all of these:

1. Move the placeholder into the nested layout and add the `Shared` project reference (`../../../Shared/Shared.csproj`).
2. Add the test project.
3. Update the project paths in `CSharp-Design-Patterns.slnx`.
4. Write the pattern README with these numbered sections, in order: Intent, Problem, Real-World Scenario, Implementation (including a "Running" subsection), How It Works, When to Use It, Pros and Cons, Alternatives, Key Takeaways, then an unnumbered References. Its code snippets and expected output must match the code.
5. Update the root README: progress badge, "Completed" count, status and link in the pattern table, and the project structure tree.

Commit message format: `feat: add <Pattern> pattern with <scenario> example, tests and README`.

## Test conventions

- Structural patterns use hand-written fakes in a `Fakes/` folder. Moq is used only in the FactoryMethod and Singleton tests.
- Code that formats or parses numbers is also tested under a comma-decimal culture through a `CultureScope` helper (see the Adapter and Bridge tests).
