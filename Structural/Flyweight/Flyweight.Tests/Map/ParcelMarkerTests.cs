using Flyweight.Map;
using Flyweight.Models;
using Flyweight.Styles;
using Flyweight.Tests.Fakes;

namespace Flyweight.Tests.Map;

public sealed class ParcelMarkerTests
{
    private readonly MarkerStyle _style =
        new MarkerStyleFactory(new FakeIconLoader()).GetStyle(ParcelStatus.Pending, DeliverySpeed.Standard);

    [Theory]
    [InlineData(-90, -180)]
    [InlineData(0, 0)]
    [InlineData(90, 180)]
    public void Marker_AcceptsPositionsUpToTheLimits(double latitude, double longitude)
    {
        var marker = new ParcelMarker("PKG-1", latitude, longitude, _style);

        Assert.Equal(latitude, marker.Latitude);
        Assert.Equal(longitude, marker.Longitude);
    }

    [Theory]
    [InlineData(-90.1)]
    [InlineData(90.1)]
    [InlineData(double.NaN)]
    public void Marker_RejectsInvalidLatitude(double latitude)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "latitude", () => new ParcelMarker("PKG-1", latitude, 0, _style));
    }

    [Theory]
    [InlineData(-180.1)]
    [InlineData(180.1)]
    [InlineData(double.NaN)]
    public void Marker_RejectsInvalidLongitude(double longitude)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            "longitude", () => new ParcelMarker("PKG-1", 0, longitude, _style));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Marker_RejectsBlankParcelId(string? parcelId)
    {
        Assert.ThrowsAny<ArgumentException>(() => new ParcelMarker(parcelId!, 0, 0, _style));
    }

    [Fact]
    public void Marker_RejectsNullStyle()
    {
        var marker = new ParcelMarker("PKG-1", 0, 0, _style);

        Assert.Throws<ArgumentNullException>(() => new ParcelMarker("PKG-1", 0, 0, null!));
        Assert.Throws<ArgumentNullException>(() => marker.ChangeStyle(null!));
        Assert.Same(_style, marker.Style);
    }
}
