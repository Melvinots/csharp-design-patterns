namespace Command.Commands;

/// <summary>The Command: one action of the customer, stored as an object that can run and reverse itself.</summary>
public interface ICartCommand
{
    /// <summary>For the customer, for example on an "Undo: ..." button.</summary>
    string Description { get; }

    void Execute();

    /// <summary>Reverses the last Execute.</summary>
    void Undo();
}
