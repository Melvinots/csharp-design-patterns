using Memento.Pages;
using Memento.Tests.Fakes;

namespace Memento.Tests.Pages;

public sealed class ProductPageTests
{
    private readonly ProductPage _page = new("Blue T-Shirt", 19.99m);

    public ProductPageTests() => _page.AddTag("cotton");

    // ---------- Saving and restoring

    [Fact]
    public void Restore_BringsBackEverything()
    {
        var snapshot = _page.CreateSnapshot();
        ChangeEverything();

        _page.Restore(snapshot);

        AssertOriginalPage();
    }

    [Fact]
    public void Snapshot_CanBeRestoredMoreThanOnce()
    {
        var snapshot = _page.CreateSnapshot();

        _page.Restore(snapshot);
        ChangeEverything(); // must change the page only, not the snapshot it was restored from
        _page.Restore(snapshot);

        AssertOriginalPage();
    }

    [Fact]
    public void CreateSnapshot_DoesNotChangeThePage()
    {
        _page.CreateSnapshot();

        AssertOriginalPage();
    }

    [Fact]
    public void Snapshot_FromAnotherPage_IsRejected_AndNothingChanges()
    {
        var otherPage = new ProductPage("Red Cap", 5m);

        Assert.Throws<ArgumentException>("snapshot", () => _page.Restore(otherPage.CreateSnapshot()));
        Assert.Throws<ArgumentException>("snapshot", () => _page.Restore(new FakeSnapshot()));
        Assert.Throws<ArgumentNullException>("snapshot", () => _page.Restore(null!));

        AssertOriginalPage();
    }

    [Fact]
    public void Summary_DescribesTheSavedPage_WhateverTheServerCulture()
    {
        var snapshot = _page.CreateSnapshot();
        ChangeEverything();

        using var culture = CultureScope.CommaDecimal();

        Assert.Equal("Blue T-Shirt, 19.99, tags: 1", snapshot.Summary);
    }

    // ---------- Editing

    [Theory]
    [InlineData(19.99, 90, 2.00)]
    [InlineData(10, 25, 7.50)]
    [InlineData(0.25, 50, 0.13)] // 0.125: the .NET default (banker's rounding) would give 0.12
    [InlineData(10, 100, 0)]
    public void ApplySale_LowersAndRoundsThePrice(decimal price, decimal percentOff, decimal expected)
    {
        var page = new ProductPage("Socks", price);

        page.ApplySale(percentOff);

        Assert.Equal(expected, page.Price);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(100.01)]
    public void ApplySale_RejectsInvalidPercentages(decimal percentOff)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _page.ApplySale(percentOff));
    }

    [Fact]
    public void InvalidText_AndNegativePrice_AreRejected()
    {
        Assert.Throws<ArgumentException>("title", () => new ProductPage(" ", 1m));
        Assert.Throws<ArgumentOutOfRangeException>("price", () => new ProductPage("Socks", -0.01m));
        Assert.Throws<ArgumentException>("title", () => _page.Rename(" "));
        Assert.Throws<ArgumentException>("tag", () => _page.AddTag(" "));

        AssertOriginalPage();
    }

    private void ChangeEverything()
    {
        _page.Rename("Changed");
        _page.ApplySale(50m);
        _page.AddTag("changed");
    }

    private void AssertOriginalPage()
    {
        Assert.Equal("Blue T-Shirt", _page.Title);
        Assert.Equal(19.99m, _page.Price);
        Assert.Equal(["cotton"], _page.Tags);
    }
}
