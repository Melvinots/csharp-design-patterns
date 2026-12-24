using Command.Carts;

namespace Command.Tests.Carts;

public sealed class ShoppingCartTests
{
    private readonly ShoppingCart _cart = new();

    [Fact]
    public void Remove_SomePieces_KeepsTheRest()
    {
        _cart.Add("Socks", 3);

        _cart.Remove("Socks", 1);

        Assert.Equal(2, _cart.GetQuantity("Socks"));
    }

    [Fact]
    public void Remove_TheLastPiece_RemovesTheProduct()
    {
        _cart.Add("Socks", 1);

        _cart.Remove("Socks", 1);

        Assert.Empty(_cart.Items);
    }

    [Fact]
    public void Remove_MoreThanThereIs_Throws_AndChangesNothing()
    {
        _cart.Add("Socks", 1);

        Assert.Throws<InvalidOperationException>(() => _cart.Remove("Socks", 2));

        Assert.Equal(1, _cart.GetQuantity("Socks"));
    }

    [Theory]
    [InlineData(" ", 1)]
    [InlineData("Socks", 0)]
    [InlineData("Socks", -1)]
    public void InvalidProductOrQuantity_IsRejected(string product, int quantity)
    {
        _cart.Add("Socks", 5);

        Assert.ThrowsAny<ArgumentException>(() => _cart.Add(product, quantity));
        Assert.ThrowsAny<ArgumentException>(() => _cart.Remove(product, quantity));
    }
}
