namespace Memento.Pages;

/// <summary>
/// The Memento, as everyone except the page sees it: something to keep and give back later.
/// The saved data itself is only visible inside <see cref="ProductPage"/>.
/// </summary>
public interface IPageSnapshot
{
    /// <summary>A short text for a list of versions.</summary>
    string Summary { get; }
}
