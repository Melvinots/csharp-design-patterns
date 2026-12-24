using Flyweight.Models;
using Flyweight.Styles;
using Flyweight.Tests.Fakes;

namespace Flyweight.Tests.Styles;

public sealed class MarkerStyleTests
{
    private readonly FakeIconLoader _iconLoader = new();
    private readonly MarkerStyle _style;

    public MarkerStyleTests()
        => _style = new MarkerStyleFactory(_iconLoader).GetStyle(ParcelStatus.InTransit, DeliverySpeed.Express);

    [Fact]
    public void Draw_UsesTheSharedStyle_AndTheValuesPassedIn()
    {
        Assert.Equal("[Blue, Express] PKG-1 at (14.5995, 120.9842)", _style.Draw("PKG-1", 14.5995, 120.9842));
    }

    [Fact]
    public void Draw_RemembersNothingFromAnEarlierCall()
    {
        var before = _style.Draw("PKG-1", 14.5995, 120.9842);

        _style.Draw("PKG-2", 10.3157, 123.8854);

        Assert.Equal(before, _style.Draw("PKG-1", 14.5995, 120.9842));
    }

    [Fact]
    public void Draw_UsesADecimalPoint_WhateverTheServerCulture()
    {
        using var culture = CultureScope.CommaDecimal();

        Assert.Equal("[Blue, Express] PKG-1 at (14.5995, 120.9842)", _style.Draw("PKG-1", 14.5995, 120.9842));
    }

    [Fact]
    public void Icon_IsNotAffected_WhenTheLoadersArrayChanges()
    {
        _iconLoader.Icon![0] = 99;

        Assert.Equal([1, 2, 3], _style.Icon.ToArray());
    }
}
