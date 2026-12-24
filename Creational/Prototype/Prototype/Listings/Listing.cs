using Prototype.Models;

namespace Prototype.Listings;

/// <summary>The Prototype: a product page in the shop that knows how to copy itself.</summary>
public abstract class Listing
{
    private readonly List<string> _tags = [];
    private readonly List<Photo> _photos = [];

    public string Sku { get; }
    public string Title { get; private set; }
    public decimal Price { get; private set; }
    public bool IsPublished { get; private set; }
    public IReadOnlyList<string> Tags => _tags;
    public IReadOnlyList<Photo> Photos => _photos;

    protected Listing(string sku, string title, decimal price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfNegative(price);

        Sku = sku;
        Title = title;
        Price = price;
    }

    /// <summary>
    /// The copy constructor. It adds to this listing's own lists, so the copy never shares a list with the source.
    /// IsPublished is left out on purpose: a copy starts as a draft.
    /// </summary>
    protected Listing(Listing source, string newSku)
        : this(newSku, source.Title, source.Price)
    {
        _tags.AddRange(source._tags);
        _photos.AddRange(source._photos);
    }

    /// <summary>Creates an independent draft. A SKU must be unique, so the copy has to get a new one.</summary>
    public abstract Listing Clone(string newSku);

    public void Rename(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title;
    }

    public void ChangePrice(decimal price)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        Price = price;
    }

    public void AddTag(string tag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        _tags.Add(tag);
    }

    public void AddPhoto(Photo photo)
    {
        ArgumentNullException.ThrowIfNull(photo);
        _photos.Add(photo);
    }

    public void Publish() => IsPublished = true;
}
