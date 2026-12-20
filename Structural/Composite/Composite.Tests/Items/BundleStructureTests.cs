using Composite.Interfaces;
using Composite.Items;

namespace Composite.Tests.Items;

public sealed class BundleStructureTests
{
    // ---------- Cycles

    [Fact]
    public void Bundle_CannotAddItself()
    {
        var bundle = new Bundle("Bundle", 0m);

        Assert.Throws<InvalidOperationException>(() => bundle.Add(bundle));
    }

    [Fact]
    public void Bundle_CannotAddAncestor()
    {
        var bundleA = new Bundle("A", 0m);
        var bundleB = new Bundle("B", 0m);
        var bundleC = new Bundle("C", 0m);

        bundleA.Add(bundleB);
        bundleB.Add(bundleC);

        Assert.Throws<InvalidOperationException>(() => bundleC.Add(bundleA));
    }

    [Fact]
    public void Bundle_WhenAddIsRejected_BundleIsUnchanged()
    {
        var bundleA = new Bundle("A", 0m);
        var bundleB = new Bundle("B", 0m);

        bundleA.Add(bundleB);

        Assert.Throws<InvalidOperationException>(() => bundleB.Add(bundleA));

        Assert.Empty(bundleB.Items);
        Assert.Single(bundleA.Items);
    }

    // ---------- Sharing (a tree may reuse a child; only a cycle is forbidden)

    [Fact]
    public void Bundle_SameProductCanBeSharedBetweenBundles()
    {
        var product = new Product("Shared Product", 100m, 2m);

        var bundleA = new Bundle("Bundle A", 0m);
        var bundleB = new Bundle("Bundle B", 0m);

        bundleA.Add(product);
        bundleB.Add(product);

        Assert.Equal(100m, bundleA.GetPrice());
        Assert.Equal(100m, bundleB.GetPrice());
    }

    [Fact]
    public void Bundle_SameBundleCanBeInTwoParents_AndIsCountedInEach()
    {
        var shared = new Bundle("Shared Set", 0m);
        shared.Add(new Product("Pen", 2m, 0.01m));

        var kitA = new Bundle("Kit A", 0m);
        var kitB = new Bundle("Kit B", 0m);
        kitA.Add(shared);
        kitB.Add(shared);

        var gift = new Bundle("Gift", 0m);
        gift.Add(kitA);
        gift.Add(kitB);

        Assert.Equal(4m, gift.GetPrice());
    }

    // ---------- Input rules

    [Fact]
    public void Bundle_CannotAddNull()
    {
        var bundle = new Bundle("Bundle", 0m);

        Assert.Throws<ArgumentNullException>(() => bundle.Add(null!));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(150)]
    public void Bundle_InvalidDiscount_Throws(decimal discount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Bundle("Bundle", discount));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Bundle_DiscountBoundaries_AreAllowed(decimal discount)
    {
        var bundle = new Bundle("Bundle", discount);

        Assert.Equal(discount, bundle.DiscountPercent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Bundle_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Bundle(name, 0m));
    }

    // ---------- Read-only children

    [Fact]
    public void Bundle_Items_CannotBeChangedThroughTheReturnedList()
    {
        var bundle = new Bundle("Bundle", 0m);
        bundle.Add(new Product("Pencil", 10m, 0.1m));

        // A caller who casts the property to IList must not be able to add children
        // behind the cycle check.
        var items = (IList<ICartItem>)bundle.Items;

        Assert.Throws<NotSupportedException>(() => items.Add(new Product("Sneaky", 1m, 0m)));
        Assert.Single(bundle.Items);
    }
}
