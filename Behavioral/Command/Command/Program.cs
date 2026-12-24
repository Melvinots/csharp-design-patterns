using Command.Carts;
using Command.Commands;
using Shared;

DemoConsole.Title("Command Pattern: A Shopping Cart with Undo");

var cart = new ShoppingCart();
var history = new CommandHistory();

DemoConsole.Section("Three actions");

Run(new AddItemCommand(cart, "T-Shirt", 1));
Run(new AddItemCommand(cart, "Socks", 2));
Run(new ClearCartCommand(cart));

DemoConsole.Section("Emptying the cart was a mistake");

Undo();
Undo();
Redo();

DemoConsole.Section("A new action clears the redo list");

Undo();
Run(new RemoveProductCommand(cart, "T-Shirt"));
DemoConsole.Info("Can redo?", history.NextRedo ?? "No");
Undo();

DemoConsole.WaitForExit();

void Run(ICartCommand command)
{
    history.Execute(command);
    Show(command.Description);
}

void Undo()
{
    var description = history.NextUndo;
    history.Undo();
    Show($"Undo: {description}");
}

void Redo()
{
    var description = history.NextRedo;
    history.Redo();
    Show($"Redo: {description}");
}

void Show(string action)
{
    var items = cart.Items.Select(item => $"{item.Value} x {item.Key}");

    DemoConsole.Success(action);
    DemoConsole.Info("Cart", cart.Items.Count == 0 ? "(empty)" : string.Join(", ", items));
    Console.WriteLine();
}
