using Command.Carts;

namespace Command.Commands;

/// <summary>A Concrete Command. Its undo needs no extra data: it takes out what it put in.</summary>
public sealed class AddItemCommand(ShoppingCart cart, string product, int quantity) : ICartCommand
{
    public string Description => $"Add {quantity} x {product}";

    public void Execute() => cart.Add(product, quantity);

    public void Undo() => cart.Remove(product, quantity);
}
