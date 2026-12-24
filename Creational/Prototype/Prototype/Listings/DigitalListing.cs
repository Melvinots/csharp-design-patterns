namespace Prototype.Listings;

/// <summary>A Concrete Prototype: a product that customers download.</summary>
public sealed class DigitalListing : Listing
{
    private readonly List<string> _fileFormats = [];

    public IReadOnlyList<string> FileFormats => _fileFormats;

    public DigitalListing(string sku, string title, decimal price)
        : base(sku, title, price)
    {
    }

    private DigitalListing(DigitalListing source, string newSku)
        : base(source, newSku)
    {
        _fileFormats.AddRange(source._fileFormats);
    }

    public override DigitalListing Clone(string newSku) => new(this, newSku);

    public void AddFileFormat(string fileFormat)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileFormat);
        _fileFormats.Add(fileFormat);
    }
}
