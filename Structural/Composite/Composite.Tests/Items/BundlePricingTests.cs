using Composite.Interfaces;
using Composite.Items;
using Composite.Tests.Fakes;

namespace Composite.Tests.Items;

public sealed class BundlePricingTests
{
    [Fact]
    public void Bundle_SumsChildrenAndAppliesDiscount()
    {
        var bundle = new Bundle("Office Kit", 10m);

        bundle.Add(new Product("Notebook", 100m, 0.5m));
        bundle.Add(new Product("Pen", 50m, 0.1m));

        Assert.Equal(135m, bundle.GetPrice());

        // Weight must not be discounted.
        Assert.Equal(0.6m, bundle.GetWeightKg());
    }

    [Fact]
    public void Bundle_AppliesNestedDiscounts()
    {
        var stationery = new Bundle("Stationery Kit", 10m);

        stationery.Add(new Product("Pencil", 6m, 0.05m));
        stationery.Add(new Product("Notebook", 4m, 0.5m));

        var mainBundle = new Bundle("Back-to-School Kit", 18m);

        mainBundle.Add(stationery);

        // (6 + 4) * 0.90 = 9.00, then 9.00 * 0.82 = 7.38
        Assert.Equal(7.38m, mainBundle.GetPrice());
    }

    [Fact]
    public void Bundle_FullDiscount_PricesAtZero()
    {
        var bundle = new Bundle("Free Kit", 100m);

        bundle.Add(new Product("Notebook", 100m, 0.5m));

        Assert.Equal(0m, bundle.GetPrice());
        Assert.Equal(0.5m, bundle.GetWeightKg());
    }

    [Fact]
    public void Bundle_EmptyBundle_ReturnsZeroPriceAndWeight()
    {
        var bundle = new Bundle("Empty Bundle", 20m);

        Assert.Equal(0m, bundle.GetPrice());
        Assert.Equal(0m, bundle.GetWeightKg());
    }

    [Fact]
    public void Bundle_HandlesDeepNesting()
    {
        ICartItem current = new Product("Deep Product", 100m, 1m);

        for (var i = 0; i < 500; i++)
        {
            var bundle = new Bundle($"Bundle {i}", 0m);
            bundle.Add(current);
            current = bundle;
        }

        Assert.Equal(100m, current.GetPrice());
        Assert.Equal(1m, current.GetWeightKg());
    }

    [Fact]
    public void Bundle_AcceptsAnyICartItemImplementation()
    {
        var bundle = new Bundle("Test Bundle", 0m);

        bundle.Add(new FakeCartItem("Fake", 100m, 2m));

        Assert.Equal(100m, bundle.GetPrice());
        Assert.Equal(2m, bundle.GetWeightKg());
    }

    [Fact]
    public void Bundle_RoundsHalfUpUsingAwayFromZero()
    {
        var bundle = new Bundle("Rounding Bundle", 0m);

        bundle.Add(new Product("Product", 1.005m, 1m));

        // Banker's rounding would give 1.00.
        Assert.Equal(1.01m, bundle.GetPrice());
    }

    [Fact]
    public void Bundle_RoundsAtEachNestedBundleBoundary()
    {
        // Each inner bundle rounds 1.005 to 1.01 BEFORE the outer bundle adds them.
        // Rounding only at the end would give 2.010 -> 2.01 instead of 1.01 + 1.01.
        var innerA = new Bundle("Inner A", 0m);
        innerA.Add(new Product("Product A", 1.005m, 1m));

        var innerB = new Bundle("Inner B", 0m);
        innerB.Add(new Product("Product B", 1.005m, 1m));

        var outer = new Bundle("Outer", 0m);
        outer.Add(innerA);
        outer.Add(innerB);

        Assert.Equal(2.02m, outer.GetPrice());
    }
}
