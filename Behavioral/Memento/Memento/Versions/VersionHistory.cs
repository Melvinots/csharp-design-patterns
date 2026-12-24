using Memento.Pages;

namespace Memento.Versions;

/// <summary>
/// The Caretaker: decides when to save and which version to restore.
/// It keeps the snapshots but cannot look inside them.
/// </summary>
public sealed class VersionHistory
{
    private readonly List<SavedVersion> _versions = [];
    private readonly ProductPage _page;

    public VersionHistory(ProductPage page)
        => _page = page ?? throw new ArgumentNullException(nameof(page));

    public IReadOnlyList<SavedVersion> Versions => _versions;

    public SavedVersion Save(string note)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(note);

        var version = new SavedVersion(_versions.Count + 1, note, _page.CreateSnapshot());
        _versions.Add(version);

        return version;
    }

    /// <summary>Goes back to a version. Later versions are kept, so it is possible to go forward again.</summary>
    public void Restore(int number)
    {
        var version = _versions.Find(version => version.Number == number)
            ?? throw new KeyNotFoundException($"There is no version {number}.");

        _page.Restore(version.Snapshot);
    }
}
