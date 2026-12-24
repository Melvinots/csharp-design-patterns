using Memento.Pages;

namespace Memento.Versions;

public sealed record SavedVersion(int Number, string Note, IPageSnapshot Snapshot);
