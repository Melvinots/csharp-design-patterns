using Flyweight.Models;
using Flyweight.Styles;
using Flyweight.Tests.Fakes;

namespace Flyweight.Tests.Styles;

public sealed class MarkerStyleFactoryTests
{
    private readonly FakeIconLoader _iconLoader = new();
    private readonly MarkerStyleFactory _factory;

    public MarkerStyleFactoryTests() => _factory = new MarkerStyleFactory(_iconLoader);

    // ---------- Sharing (the point of the pattern)

    [Fact]
    public void GetStyle_SameKey_ReturnsTheSameInstance_AndLoadsTheIconOnce()
    {
        var first = _factory.GetStyle(ParcelStatus.InTransit, DeliverySpeed.Express);
        var second = _factory.GetStyle(ParcelStatus.InTransit, DeliverySpeed.Express);

        Assert.Same(first, second);
        Assert.Equal((ParcelStatus.InTransit, DeliverySpeed.Express), Assert.Single(_iconLoader.Loads));
    }

    [Fact]
    public void GetStyle_EveryKey_HasItsOwnStyle()
    {
        var styles = (
            from status in Enum.GetValues<ParcelStatus>()
            from speed in Enum.GetValues<DeliverySpeed>()
            select (status, speed, style: _factory.GetStyle(status, speed))).ToList();

        Assert.All(styles, entry =>
        {
            Assert.Equal(entry.status, entry.style.Status);
            Assert.Equal(entry.speed, entry.style.Speed);
        });
        Assert.Equal(10, styles.Select(entry => entry.style).Distinct().Count());
        Assert.Equal(10, _factory.StyleCount);
    }

    [Fact]
    public void NewFactory_HasNoStyles_UntilOneIsRequested()
    {
        Assert.Equal(0, _factory.StyleCount);
        Assert.Empty(_iconLoader.Loads);
    }

    [Fact]
    public void GetStyle_FromManyThreads_ReturnsOneInstance()
    {
        var styles = new MarkerStyle[1_000];

        Parallel.For(0, styles.Length, i =>
            styles[i] = _factory.GetStyle(ParcelStatus.Delivered, DeliverySpeed.Standard));

        Assert.All(styles, style => Assert.Same(styles[0], style));
        Assert.Equal(1, _factory.StyleCount);
    }

    // ---------- Contents of a style

    [Theory]
    [InlineData(ParcelStatus.Pending, "Gray")]
    [InlineData(ParcelStatus.InTransit, "Blue")]
    [InlineData(ParcelStatus.OutForDelivery, "Orange")]
    [InlineData(ParcelStatus.Delivered, "Green")]
    [InlineData(ParcelStatus.Delayed, "Red")]
    public void GetStyle_UsesTheColorOfTheStatus(ParcelStatus status, string expectedColor)
    {
        Assert.Equal(expectedColor, _factory.GetStyle(status, DeliverySpeed.Standard).Color);
    }

    // ---------- Input rules and failures

    [Fact]
    public void GetStyle_UndefinedStatus_Throws_BeforeLoadingAnything()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "status", () => _factory.GetStyle((ParcelStatus)99, DeliverySpeed.Standard));

        Assert.Empty(_iconLoader.Loads);
        Assert.Equal(0, _factory.StyleCount);
    }

    [Fact]
    public void GetStyle_UndefinedSpeed_Throws_BeforeLoadingAnything()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "speed", () => _factory.GetStyle(ParcelStatus.Pending, (DeliverySpeed)99));

        Assert.Empty(_iconLoader.Loads);
        Assert.Equal(0, _factory.StyleCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(new byte[0])]
    public void GetStyle_MissingIcon_Throws_AndTheNextCallTriesAgain(byte[]? missingIcon)
    {
        _iconLoader.Icon = missingIcon;

        Assert.Throws<InvalidOperationException>(
            () => _factory.GetStyle(ParcelStatus.Pending, DeliverySpeed.Standard));

        _iconLoader.Icon = [1, 2, 3];

        Assert.Equal([1, 2, 3], _factory.GetStyle(ParcelStatus.Pending, DeliverySpeed.Standard).Icon.ToArray());
    }

    [Fact]
    public void Factory_RejectsNullLoader()
    {
        Assert.Throws<ArgumentNullException>(() => new MarkerStyleFactory(null!));
    }
}
