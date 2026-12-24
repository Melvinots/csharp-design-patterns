using System.Globalization;
using Mediator.Controls;

namespace Mediator.Checkout;

/// <summary>
/// The Concrete Mediator: knows all controls and contains every rule about how they work together.
/// </summary>
public sealed class CheckoutForm : IFormMediator
{
    private static readonly Dictionary<string, Dictionary<string, decimal>> ShippingFees = new()
    {
        ["Philippines"] = new() { ["Standard"] = 100m, ["Express"] = 250m },
        ["Germany"] = new() { ["Standard"] = 500m }
    };

    private readonly decimal _subtotal;

    public Dropdown Country { get; }
    public Dropdown Shipping { get; }
    public Checkbox AcceptTerms { get; }
    public Button PlaceOrder { get; }

    /// <summary>The text next to the button.</summary>
    public string TotalText { get; private set; } = "";

    /// <summary>Null until the customer has placed the order.</summary>
    public PlacedOrder? Order { get; private set; }

    public CheckoutForm(decimal subtotal)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(subtotal);
        _subtotal = subtotal;

        Country = new Dropdown(this);
        Shipping = new Dropdown(this);
        AcceptTerms = new Checkbox(this);
        PlaceOrder = new Button(this);

        Country.SetOptions(ShippingFees.Keys);
        Refresh();
    }

    void IFormMediator.OnChanged(FormControl control)
    {
        if (control == Country)
            Shipping.SetOptions(ShippingFees[Country.Selected!].Keys);

        if (control == PlaceOrder)
            Order = new PlacedOrder(Country.Selected!, Shipping.Selected!, _subtotal + FindShippingFee()!.Value);

        Refresh();
    }

    // Everything that depends on other controls is worked out again after each change.
    private void Refresh()
    {
        var shippingFee = FindShippingFee();

        TotalText = shippingFee is null
            ? $"{Format(_subtotal)} + shipping"
            : Format(_subtotal + shippingFee.Value);

        PlaceOrder.IsEnabled = shippingFee is not null && AcceptTerms.IsChecked && Order is null;
    }

    /// <returns>Null if the customer has not selected a country and a shipping option yet.</returns>
    private decimal? FindShippingFee()
        => Country.Selected is null || Shipping.Selected is null
            ? null
            : ShippingFees[Country.Selected][Shipping.Selected];

    private static string Format(decimal amount) => amount.ToString("F2", CultureInfo.InvariantCulture);
}
