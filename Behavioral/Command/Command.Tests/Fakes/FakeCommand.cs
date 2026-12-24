using Command.Commands;

namespace Command.Tests.Fakes;

/// <summary>A command without a cart. Writes what happens to a shared log and can be told to fail.</summary>
public sealed class FakeCommand(string name, List<string> log) : ICartCommand
{
    public bool Fails { get; set; }

    public string Description => name;

    public void Execute() => Write("execute");

    public void Undo() => Write("undo");

    private void Write(string action)
    {
        if (Fails)
            throw new InvalidOperationException($"{name} failed.");

        log.Add($"{action} {name}");
    }
}
