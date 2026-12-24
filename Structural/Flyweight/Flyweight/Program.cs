using System.Globalization;
using Flyweight.Icons;
using Flyweight.Map;
using Flyweight.Models;
using Flyweight.Styles;
using Shared;

DemoConsole.Title("Flyweight Pattern: Delivery Map Markers");

var styleFactory = new MarkerStyleFactory(new SimulatedIconLoader());
var map = new DeliveryMap(styleFactory);

DemoConsole.Section("Same status and speed: one shared style");

var manila = map.AddParcel("PKG-001", 14.5995, 120.9842, ParcelStatus.InTransit, DeliverySpeed.Express);
var cebu = map.AddParcel("PKG-002", 10.3157, 123.8854, ParcelStatus.InTransit, DeliverySpeed.Express);

ShowBoth();

DemoConsole.Section("PKG-001 is delivered: it switches style, PKG-002 is untouched");

map.UpdateStatus("PKG-001", ParcelStatus.Delivered);

ShowBoth();

DemoConsole.Section("Memory held by 10,000 markers");

const int markerCount = 10_000;

// Without the pattern: a new factory per marker shares nothing, so every marker gets its own style and icon.
var withoutSharing = MeasureMegabytes(() => CreateMarkers(() => new MarkerStyleFactory(new SimulatedIconLoader())));

// With the pattern: one factory for all markers.
var sharedFactory = new MarkerStyleFactory(new SimulatedIconLoader());
var withSharing = MeasureMegabytes(() => CreateMarkers(() => sharedFactory));

DemoConsole.Table(
    ["Approach", "Styles", "Memory"],
    [
        ["Without sharing", markerCount.ToString(CultureInfo.InvariantCulture), withoutSharing],
        ["With flyweight", sharedFactory.StyleCount.ToString(CultureInfo.InvariantCulture), withSharing]
    ]);

DemoConsole.WaitForExit();

void ShowBoth()
{
    DemoConsole.Info("Marker", manila.Draw());
    DemoConsole.Info("Marker", cebu.Draw());
    DemoConsole.Info("Same style?", ReferenceEquals(manila.Style, cebu.Style));
    DemoConsole.Info("Styles created", styleFactory.StyleCount);
    Console.WriteLine();
}

static ParcelMarker[] CreateMarkers(Func<MarkerStyleFactory> getFactory)
{
    var statuses = Enum.GetValues<ParcelStatus>();
    var markers = new ParcelMarker[markerCount];

    for (var i = 0; i < markers.Length; i++)
    {
        var style = getFactory().GetStyle(statuses[i % statuses.Length], DeliverySpeed.Standard);
        markers[i] = new ParcelMarker($"PKG-{i}", 14.5995, 120.9842, style);
    }

    return markers;
}

static string MeasureMegabytes(Func<ParcelMarker[]> createMarkers)
{
    var before = GC.GetTotalMemory(forceFullCollection: true);
    var markers = createMarkers();
    var after = GC.GetTotalMemory(forceFullCollection: true);

    GC.KeepAlive(markers); // the markers must still be in memory when "after" is measured

    return string.Create(CultureInfo.InvariantCulture, $"{(after - before) / 1024.0 / 1024.0:F1} MB");
}
