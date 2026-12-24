using Prototype.Listings;

namespace Prototype.Templates;

/// <summary>
/// The Prototype Registry: keeps ready-made listings by name and hands out copies.
/// It only knows <see cref="Listing"/>, never the concrete classes.
/// </summary>
public sealed class ListingTemplates
{
    private readonly Dictionary<string, Listing> _templates = [];

    public void Register(string name, Listing listing)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(listing);

        // Store a copy, so later changes to the caller's listing do not change the template.
        if (!_templates.TryAdd(name, listing.Clone(listing.Sku)))
            throw new InvalidOperationException($"A template named '{name}' already exists.");
    }

    public Listing Create(string name, string newSku)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!_templates.TryGetValue(name, out var template))
            throw new KeyNotFoundException($"There is no template named '{name}'.");

        return template.Clone(newSku);
    }
}
