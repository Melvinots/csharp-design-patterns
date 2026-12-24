using Command.Carts;

namespace Command.Commands;

/// <summary>A Concrete Command that remembers everything that was in the cart.</summary>
public sealed class ClearCartCommand(ShoppingCart cart) : ICartCommand
{
    private KeyValuePair<string, int>[] _removedItems = [];

    public string Description => "Empty the cart";

    public void Execute()
    {
        _removedItems = cart.Items.ToArray(); // a copy, because the cart is about to change

        foreach (var (product, quantity) in _removedItems)
        {
            cart.Remove(product, quantity);
        }
    }

    public void Undo()
    {
        foreach (var (product, quantity) in _removedItems)
        {
            cart.Add(product, quantity);
        }
    }
}
