using System.Globalization;
using Shared;
using Strategy.Carts;
using Strategy.Discounts;

DemoConsole.Title("Strategy Pattern: Promo Codes in a Shopping Cart");

string[] promoCodes = ["(none)", "SAVE10", "WELCOME200", "3FOR2"];

var largeCart = new ShoppingCart();
largeCart.Add(new CartItem("T-Shirt", 400m, quantity: 3));
largeCart.Add(new CartItem("Socks", 100m, quantity: 2));

DemoConsole.Section("3 T-shirts and 2 pairs of socks");
TryEveryCode(largeCart);

var smallCart = new ShoppingCart();
smallCart.Add(new CartItem("Socks", 100m, quantity: 2));

DemoConsole.Section("Only 2 pairs of socks: the same codes, other results");
TryEveryCode(smallCart);

DemoConsole.WaitForExit();

void TryEveryCode(ShoppingCart cart)
{
    var rows = new List<string[]>();

    foreach (var promoCode in promoCodes)
    {
        // The same cart object gets another discount rule at runtime.
        cart.ApplyDiscount(GetDiscount(promoCode));

        rows.Add([promoCode, Format(cart.Subtotal), Format(cart.Discount), Format(cart.Total)]);
    }

    DemoConsole.Table(["Promo code", "Subtotal", "Discount", "Total"], rows);
}

// The only place that knows which code belongs to which strategy.
static IDiscountStrategy GetDiscount(string promoCode) => promoCode switch
{
    "(none)" => new NoDiscount(),
    "SAVE10" => new PercentageDiscount(10m),
    "WELCOME200" => new FixedAmountDiscount(200m, minimumSpend: 1000m),
    "3FOR2" => new BuyTwoGetOneFreeDiscount(),
    _ => throw new InvalidOperationException($"Unknown promo code '{promoCode}'.")
};

static string Format(decimal amount) => amount.ToString("F2", CultureInfo.InvariantCulture);
