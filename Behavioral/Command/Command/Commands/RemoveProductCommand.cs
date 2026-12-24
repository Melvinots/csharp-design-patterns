using Command.Carts;

namespace Command.Commands;

/// <summary>A Concrete Command that has to remember how many pieces it removed, or it could not put them back.</summary>
public sealed class RemoveProductCommand(ShoppingCart cart, string product) : ICartCommand
{
    private int _removedQuantity;

    public string Description => $"Remove {product}";

    public void Execute()
    {
        var quantity = cart.GetQuantity(product);

        if (quantity == 0)
            throw new InvalidOperationException($"There is no {product} in the cart.");

        cart.Remove(product, quantity);
        _removedQuantity = quantity;
    }

    public void Undo() => cart.Add(product, _removedQuantity);
}
