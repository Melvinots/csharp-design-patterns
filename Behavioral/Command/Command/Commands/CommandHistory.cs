namespace Command.Commands;

/// <summary>
/// The Invoker: runs commands and remembers them for undo and redo.
/// It never knows what a command does, not even that there is a cart.
/// </summary>
public sealed class CommandHistory
{
    private readonly Stack<ICartCommand> _done = new();
    private readonly Stack<ICartCommand> _undone = new();

    /// <summary>What Undo would reverse, or null if there is nothing.</summary>
    public string? NextUndo => _done.TryPeek(out var command) ? command.Description : null;

    /// <summary>What Redo would repeat, or null if there is nothing.</summary>
    public string? NextRedo => _undone.TryPeek(out var command) ? command.Description : null;

    public void Execute(ICartCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        command.Execute(); // first, so a command that fails is never remembered

        _done.Push(command);
        _undone.Clear(); // after a new action, the undone ones no longer fit
    }

    public void Undo()
    {
        if (!_done.TryPeek(out var command))
            throw new InvalidOperationException("There is nothing to undo.");

        command.Undo();
        _undone.Push(_done.Pop());
    }

    public void Redo()
    {
        if (!_undone.TryPeek(out var command))
            throw new InvalidOperationException("There is nothing to redo.");

        command.Execute();
        _done.Push(_undone.Pop());
    }
}
