using System.Globalization;

namespace Memento.Pages;

/// <summary>The Originator: a product page that can save its own state and go back to it.</summary>
public sealed class ProductPage
{
    private readonly List<string> _tags = [];

    public string Title { get; private set; }
    public decimal Price { get; private set; }
    public IReadOnlyList<string> Tags => _tags;

    public ProductPage(string title, decimal price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfNegative(price);

        Title = title;
        Price = price;
    }

    public void Rename(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title;
    }

    public void AddTag(string tag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        _tags.Add(tag);
    }

    /// <summary>Lowers the price and rounds it to cents. The old price cannot be calculated back from the new one.</summary>
    public void ApplySale(decimal percentOff)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(percentOff);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percentOff, 100m);

        Price = Math.Round(Price * (100m - percentOff) / 100m, 2, MidpointRounding.AwayFromZero);
    }

    // The tags are copied, so later changes to the page do not change the snapshot.
    public IPageSnapshot CreateSnapshot() => new Snapshot(this, Title, Price, [.. _tags]);

    public void Restore(IPageSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot is not Snapshot saved || saved.Page != this)
            throw new ArgumentException("This snapshot was not made by this page.", nameof(snapshot));

        Title = saved.Title;
        Price = saved.Price;
        _tags.Clear();
        _tags.AddRange(saved.Tags);
    }

    /// <summary>The real memento. It is private, so no other class can read or change what was saved.</summary>
    private sealed class Snapshot(ProductPage page, string title, decimal price, string[] tags) : IPageSnapshot
    {
        public ProductPage Page => page;
        public string Title => title;
        public decimal Price => price;
        public string[] Tags => tags;

        public string Summary => string.Create(
            CultureInfo.InvariantCulture,
            $"{title}, {price:F2}, tags: {tags.Length}");
    }
}
