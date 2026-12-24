using Command.Commands;
using Command.Tests.Fakes;

namespace Command.Tests.Commands;

/// <summary>The history is tested with fake commands, which proves that it does not need a cart.</summary>
public sealed class CommandHistoryTests
{
    private readonly List<string> _log = [];
    private readonly CommandHistory _history = new();
    private readonly FakeCommand _a;
    private readonly FakeCommand _b;

    public CommandHistoryTests()
    {
        _a = new FakeCommand("A", _log);
        _b = new FakeCommand("B", _log);
    }

    [Fact]
    public void Undo_GoesBackwards_AndRedo_GoesForwardsAgain()
    {
        _history.Execute(_a);
        _history.Execute(_b);
        _history.Undo();
        _history.Undo();
        _history.Redo();
        _history.Redo();

        Assert.Equal(["execute A", "execute B", "undo B", "undo A", "execute A", "execute B"], _log);
    }

    [Fact]
    public void NextUndoAndNextRedo_DescribeTheNextStep()
    {
        Assert.Null(_history.NextUndo);
        Assert.Null(_history.NextRedo);

        _history.Execute(_a);
        _history.Execute(_b);
        _history.Undo();

        Assert.Equal("A", _history.NextUndo);
        Assert.Equal("B", _history.NextRedo);

        _history.Redo();

        Assert.Equal("B", _history.NextUndo); // a repeated command can be undone again
        Assert.Null(_history.NextRedo);
    }

    [Fact]
    public void ANewCommand_ClearsTheRedoList()
    {
        _history.Execute(_a);
        _history.Undo();

        _history.Execute(_b);

        Assert.Null(_history.NextRedo);
        Assert.Throws<InvalidOperationException>(() => _history.Redo());
    }

    [Fact]
    public void NothingToUndoOrRedo_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => _history.Undo());
        Assert.Throws<InvalidOperationException>(() => _history.Redo());
    }

    // ---------- Commands that fail

    [Fact]
    public void FailedCommand_IsNotRemembered_AndRedoStaysPossible()
    {
        _history.Execute(_a);
        _history.Undo();
        _b.Fails = true;

        Assert.Throws<InvalidOperationException>(() => _history.Execute(_b));

        Assert.Null(_history.NextUndo);
        Assert.Equal("A", _history.NextRedo);
    }

    [Fact]
    public void FailedUndo_CanBeTriedAgain()
    {
        _history.Execute(_a);
        _a.Fails = true;

        Assert.Throws<InvalidOperationException>(() => _history.Undo());

        Assert.Equal("A", _history.NextUndo);
        Assert.Null(_history.NextRedo);
    }

    [Fact]
    public void FailedRedo_CanBeTriedAgain()
    {
        _history.Execute(_a);
        _history.Undo();
        _a.Fails = true;

        Assert.Throws<InvalidOperationException>(() => _history.Redo());

        Assert.Null(_history.NextUndo);
        Assert.Equal("A", _history.NextRedo);
    }

    [Fact]
    public void NullCommand_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => _history.Execute(null!));
    }
}
