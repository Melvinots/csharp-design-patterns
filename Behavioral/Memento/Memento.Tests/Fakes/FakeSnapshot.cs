using Memento.Pages;

namespace Memento.Tests.Fakes;

/// <summary>A snapshot that no page has made.</summary>
public sealed class FakeSnapshot : IPageSnapshot
{
    public string Summary => "Fake";
}
