using Memento.Pages;
using Memento.Versions;

namespace Memento.Tests.Versions;

public sealed class VersionHistoryTests
{
    private readonly ProductPage _page = new("First", 10m);
    private readonly VersionHistory _history;

    public VersionHistoryTests() => _history = new VersionHistory(_page);

    [Fact]
    public void Save_NumbersTheVersions_AndKeepsTheNotes()
    {
        var first = _history.Save("One");
        _page.Rename("Second");
        var second = _history.Save("Two");

        Assert.Equal([first, second], _history.Versions);
        Assert.Equal((1, "One"), (first.Number, first.Note));
        Assert.Equal((2, "Two"), (second.Number, second.Note));
        Assert.StartsWith("First", first.Snapshot.Summary);
        Assert.StartsWith("Second", second.Snapshot.Summary);
    }

    [Fact]
    public void Restore_GoesToAnyVersion_BackAndForward()
    {
        _history.Save("One");
        _page.Rename("Second");
        _history.Save("Two");
        _page.Rename("Third");
        _history.Save("Three");

        _history.Restore(1);
        Assert.Equal("First", _page.Title);

        _history.Restore(3);
        Assert.Equal("Third", _page.Title);

        _history.Restore(2);
        Assert.Equal("Second", _page.Title);

        Assert.Equal(3, _history.Versions.Count);
    }

    [Fact]
    public void Save_AfterRestore_AddsANewVersion()
    {
        _history.Save("One");
        _page.Rename("Second");
        _history.Save("Two");
        _history.Restore(1);

        _page.Rename("Other");
        _history.Save("Three");

        Assert.Equal([1, 2, 3], _history.Versions.Select(version => version.Number));
        _history.Restore(2);
        Assert.Equal("Second", _page.Title);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Restore_UnknownVersion_Throws_AndChangesNothing(int number)
    {
        _history.Save("One");
        _page.Rename("Second");

        Assert.Throws<KeyNotFoundException>(() => _history.Restore(number));

        Assert.Equal("Second", _page.Title);
    }

    [Fact]
    public void InvalidInput_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new VersionHistory(null!));
        Assert.Throws<ArgumentException>("note", () => _history.Save(" "));
        Assert.Empty(_history.Versions);
    }
}
