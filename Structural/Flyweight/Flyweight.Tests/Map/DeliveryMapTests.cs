using Flyweight.Map;
using Flyweight.Models;
using Flyweight.Styles;
using Flyweight.Tests.Fakes;

namespace Flyweight.Tests.Map;

public sealed class DeliveryMapTests
{
    private readonly FakeIconLoader _iconLoader = new();
    private readonly MarkerStyleFactory _factory;
    private readonly DeliveryMap _map;

    public DeliveryMapTests()
    {
        _factory = new MarkerStyleFactory(_iconLoader);
        _map = new DeliveryMap(_factory);
    }

    // ---------- Sharing

    [Fact]
    public void TenThousandParcels_ShareTenStyles()
    {
        for (var i = 0; i < 10_000; i++)
        {
            _map.AddParcel($"PKG-{i}", 14.5, 121.0, (ParcelStatus)(i % 5), (DeliverySpeed)(i / 5 % 2));
        }

        Assert.Equal(10_000, _map.Markers.Count);
        Assert.Equal(10, _map.Markers.Select(marker => marker.Style).Distinct().Count());
        Assert.Equal(10, _iconLoader.Loads.Count);
    }

    [Fact]
    public void TwoMaps_WithTheSameFactory_ShareStyles()
    {
        var otherMap = new DeliveryMap(_factory);

        var first = _map.AddParcel("PKG-1", 14.5, 121.0, ParcelStatus.Pending, DeliverySpeed.Standard);
        var second = otherMap.AddParcel("PKG-2", 10.3, 123.9, ParcelStatus.Pending, DeliverySpeed.Standard);

        Assert.Same(first.Style, second.Style);
    }

    [Fact]
    public void MarkersWithTheSameStyle_KeepTheirOwnIdAndPosition()
    {
        var manila = _map.AddParcel("PKG-1", 14.5995, 120.9842, ParcelStatus.InTransit, DeliverySpeed.Express);
        var cebu = _map.AddParcel("PKG-2", 10.3157, 123.8854, ParcelStatus.InTransit, DeliverySpeed.Express);

        Assert.Same(manila.Style, cebu.Style);
        Assert.Equal("[Blue, Express] PKG-1 at (14.5995, 120.9842)", manila.Draw());
        Assert.Equal("[Blue, Express] PKG-2 at (10.3157, 123.8854)", cebu.Draw());
    }

    // ---------- Changing one marker

    [Fact]
    public void UpdateStatus_ChangesOnlyThatMarker()
    {
        var first = _map.AddParcel("PKG-1", 14.5, 121.0, ParcelStatus.InTransit, DeliverySpeed.Express);
        var second = _map.AddParcel("PKG-2", 10.3, 123.9, ParcelStatus.InTransit, DeliverySpeed.Express);

        _map.UpdateStatus("PKG-1", ParcelStatus.Delivered);

        Assert.Same(_factory.GetStyle(ParcelStatus.Delivered, DeliverySpeed.Express), first.Style);
        Assert.Same(_factory.GetStyle(ParcelStatus.InTransit, DeliverySpeed.Express), second.Style);
        Assert.Equal(ParcelStatus.InTransit, second.Style.Status);
    }

    [Fact]
    public void UpdateStatus_WithUndefinedStatus_KeepsTheOldStyle()
    {
        var marker = _map.AddParcel("PKG-1", 14.5, 121.0, ParcelStatus.InTransit, DeliverySpeed.Express);
        var before = marker.Style;

        Assert.Throws<ArgumentOutOfRangeException>(() => _map.UpdateStatus("PKG-1", (ParcelStatus)99));

        Assert.Same(before, marker.Style);
    }

    [Fact]
    public void UpdateStatus_UnknownParcel_Throws()
    {
        Assert.Throws<KeyNotFoundException>(() => _map.UpdateStatus("PKG-404", ParcelStatus.Delivered));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void UpdateStatus_BlankParcelId_Throws(string? parcelId)
    {
        Assert.ThrowsAny<ArgumentException>(() => _map.UpdateStatus(parcelId!, ParcelStatus.Delivered));
    }

    // ---------- Input rules

    [Fact]
    public void AddParcel_Duplicate_Throws_AndKeepsTheFirst()
    {
        var first = _map.AddParcel("PKG-1", 14.5, 121.0, ParcelStatus.Pending, DeliverySpeed.Standard);

        Assert.Throws<InvalidOperationException>(
            () => _map.AddParcel("PKG-1", 10.3, 123.9, ParcelStatus.Delivered, DeliverySpeed.Express));

        Assert.Same(first, Assert.Single(_map.Markers));
    }

    [Fact]
    public void Map_RejectsNullFactory()
    {
        Assert.Throws<ArgumentNullException>(() => new DeliveryMap(null!));
    }
}
