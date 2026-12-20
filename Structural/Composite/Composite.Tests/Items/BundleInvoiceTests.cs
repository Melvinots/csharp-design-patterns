using Composite.Interfaces;
using Composite.Items;
using Composite.Tests.Fakes;

namespace Composite.Tests.Items;

public sealed class BundleInvoiceTests
{
    [Fact]
    public void ToInvoiceLines_ReturnsCorrectDepthAndOrder()
    {
        var innerBundle = new Bundle("Inner Kit", 10m);

        innerBundle.Add(new Product("Pencil", 6m, 0.05m));
        innerBundle.Add(new Product("Notebook", 4m, 0.5m));

        var outerBundle = new Bundle("Outer Kit", 18m);

        outerBundle.Add(innerBundle);
        outerBundle.Add(new Product("Bag", 20m, 1m));

        var lines = outerBundle.ToInvoiceLines().ToList();

        Assert.Collection(
            lines,
            line => { Assert.Equal(0, line.Depth); Assert.Equal("Outer Kit", line.Name); Assert.Equal(23.78m, line.Amount); },
            line => { Assert.Equal(1, line.Depth); Assert.Equal("Inner Kit", line.Name); Assert.Equal(9m, line.Amount); },
            line => { Assert.Equal(2, line.Depth); Assert.Equal("Pencil", line.Name); Assert.Equal(6m, line.Amount); },
            line => { Assert.Equal(2, line.Depth); Assert.Equal("Notebook", line.Name); Assert.Equal(4m, line.Amount); },
            line => { Assert.Equal(1, line.Depth); Assert.Equal("Bag", line.Name); Assert.Equal(20m, line.Amount); });
    }

    [Fact]
    public void ToInvoiceLines_EmptyBundle_IsOnlyItself()
    {
        var bundle = new Bundle("Empty Kit", 10m);

        var line = Assert.Single(bundle.ToInvoiceLines());

        Assert.Equal(0, line.Depth);
        Assert.Equal("Empty Kit", line.Name);
        Assert.Equal(0m, line.Amount);
    }

    [Fact]
    public void ToInvoiceLines_KeepsTheDepthOfOtherComposites()
    {
        // The section reports its child at depth 1. Inside a kit that must become depth 2:
        // the bundle shifts what it receives and never flattens it.
        var kit = new Bundle("Kit", 0m);
        kit.Add(new FakeSectionItem());

        var lines = kit.ToInvoiceLines().ToList();

        Assert.Equal(3, lines.Count);
        Assert.Equal(0, lines[0].Depth);
        Assert.Equal(1, lines[1].Depth);
        Assert.Equal(2, lines[2].Depth);
        Assert.Equal("Section child", lines[2].Name);
    }

    [Fact]
    public void ToInvoiceLines_HandlesDeepNesting()
    {
        ICartItem current = new Product("Deep Product", 100m, 1m);

        for (var i = 0; i < 500; i++)
        {
            var bundle = new Bundle($"Bundle {i}", 0m);
            bundle.Add(current);
            current = bundle;
        }

        var lines = current.ToInvoiceLines().ToList();

        Assert.Equal(501, lines.Count);
        Assert.Equal(0, lines[0].Depth);
        Assert.Equal(500, lines[^1].Depth);
        Assert.Equal("Deep Product", lines[^1].Name);
    }
}
