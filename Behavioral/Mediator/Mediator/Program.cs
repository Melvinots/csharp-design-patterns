using Mediator.Checkout;
using Shared;

DemoConsole.Title("Mediator Pattern: A Checkout Form");

var form = new CheckoutForm(subtotal: 1000m);

DemoConsole.Section("The customer fills in the form");

Show("The form opens");

form.Country.Select("Philippines");
Show("Selects the Philippines");

form.Shipping.Select("Express");
Show("Selects Express");

form.AcceptTerms.Toggle();
Show("Accepts the terms");

DemoConsole.Section("One change affects the whole form");

form.Country.Select("Germany");
Show("Changes the country to Germany");
DemoConsole.Note("There is no Express to Germany, so the selection, the total and the button changed too.");
Console.WriteLine();

form.Shipping.Select("Standard");
Show("Selects Standard");

form.PlaceOrder.Click();
Show("Clicks Place order");
DemoConsole.Info("Order placed", $"{form.Order!.Country}, {form.Order.Shipping}");

DemoConsole.WaitForExit();

void Show(string whatHappened)
{
    DemoConsole.Success(whatHappened);
    DemoConsole.Info("Shipping", form.Shipping.Selected ?? "(nothing selected)");
    DemoConsole.Info("Shipping options", string.Join(", ", form.Shipping.Options));
    DemoConsole.Info("Total", form.TotalText);
    DemoConsole.Info("Place order", form.PlaceOrder.IsEnabled ? "Enabled" : "Disabled");
    Console.WriteLine();
}
