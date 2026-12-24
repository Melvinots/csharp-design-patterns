using Command.Carts;
using Command.Commands;

namespace Command.Tests.Commands;

public sealed class CartCommandTests
{
    private readonly ShoppingCart _cart = new();

    public CartCommandTests()
    {
        _cart.Add("Socks", 2);
        _cart.Add("T-Shirt", 1);
    }

    public static TheoryData<string> CommandNames => ["add new", "add more", "remove", "clear"];

    private ICartCommand Create(string name) => name switch
    {
        "add new" => new AddItemCommand(_cart, "Cap", 3),
        "add more" => new AddItemCommand(_cart, "Socks", 3),
        "remove" => new RemoveProductCommand(_cart, "Socks"),
        "clear" => new ClearCartCommand(_cart),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    // ---------- The rule for every command

    [Theory]
    [MemberData(nameof(CommandNames))]
    public void Undo_RestoresTheCart_AndExecuteCanRunAgain(string name)
    {
        var command = Create(name);
        var before = Snapshot();

        command.Execute();
        var after = Snapshot();
        Assert.NotEqual(before, after);

        command.Undo();
        Assert.Equal(before, Snapshot());

        command.Execute();
        Assert.Equal(after, Snapshot());

        command.Undo();
        Assert.Equal(before, Snapshot());
    }

    // ---------- What each command does

    [Fact]
    public void Add_IncreasesTheQuantity()
    {
        new AddItemCommand(_cart, "Socks", 3).Execute();

        Assert.Equal(5, _cart.GetQuantity("Socks"));
    }

    [Fact]
    public void Remove_TakesOutAllPiecesOfOneProduct()
    {
        new RemoveProductCommand(_cart, "Socks").Execute();

        Assert.Equal(["1 x T-Shirt"], Snapshot());
    }

    [Fact]
    public void Remove_ProductThatIsNotInTheCart_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => new RemoveProductCommand(_cart, "Cap").Execute());
    }

    [Fact]
    public void Clear_EmptiesTheCart()
    {
        new ClearCartCommand(_cart).Execute();

        Assert.Empty(_cart.Items);
    }

    [Fact]
    public void CreatingACommand_DoesNothingYet()
    {
        var before = Snapshot();

        foreach (var name in CommandNames)
            Create((string)name);

        Assert.Equal(before, Snapshot());
    }

    [Fact]
    public void Descriptions_AreReadable()
    {
        Assert.Equal("Add 3 x Socks", Create("add more").Description);
        Assert.Equal("Remove Socks", Create("remove").Description);
        Assert.Equal("Empty the cart", Create("clear").Description);
    }

    private string[] Snapshot() => [.. _cart.Items.Select(item => $"{item.Value} x {item.Key}")];
}
