using AbstractFactory.Interfaces;
using AbstractFactory.Models;

namespace AbstractFactory.Services;

/// <summary>
/// The Client: creates a receipt for any market. It only knows the interfaces and never asks which market it is in.
/// </summary>
public sealed class CheckoutService
{
    private readonly ITaxPolicy _taxPolicy;
    private readonly IPriceFormatter _priceFormatter;

    public CheckoutService(IMarketFactory marketFactory)
    {
        ArgumentNullException.ThrowIfNull(marketFactory);

        // One factory creates both, so a tax rule can never meet another market's price format.
        _taxPolicy = marketFactory.CreateTaxPolicy();
        _priceFormatter = marketFactory.CreatePriceFormatter();
    }

    public IReadOnlyList<ReceiptLine> CreateReceipt(IReadOnlyCollection<CartItem> cart)
    {
        ArgumentNullException.ThrowIfNull(cart);

        if (cart.Count == 0)
            throw new ArgumentException("The cart is empty.", nameof(cart));

        var breakdown = _taxPolicy.Calculate(cart.Sum(item => item.Price));

        return
        [
            .. cart.Select(item => ToLine(item.Name, item.Price)),
            ToLine("Net", breakdown.Net),
            ToLine("Tax", breakdown.Tax),
            ToLine("Total to pay", breakdown.Total)
        ];
    }

    private ReceiptLine ToLine(string label, decimal amount) => new(label, _priceFormatter.Format(amount));
}
