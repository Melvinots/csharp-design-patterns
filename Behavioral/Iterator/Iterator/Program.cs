using System.Globalization;
using Iterator.Orders;
using Iterator.Paging;
using Shared;

DemoConsole.Title("Iterator Pattern: An Order History in Pages");

Order[] orders =
[
    new(1001, 250m), new(1002, 90m), new(1003, 120m),
    new(1004, 60m), new(1005, 700m), new(1006, 45m),
    new(1007, 310m)
];

DemoConsole.Section("A simple foreach over 7 orders, 3 per page");

var source = new SimulatedOrderSource(orders, pageSize: 3);
var rows = new List<string[]>();

foreach (var order in new OrderHistory(source))
{
    // The caller does not know about pages. We only look at the source to see what happens behind the scenes.
    rows.Add([Text(order.Id), Text(order.Total), Text(source.PagesLoaded)]);
}

DemoConsole.Table(["Order", "Total", "Pages loaded so far"], rows);

DemoConsole.Section("Stop early: the first order above 500");

source = new SimulatedOrderSource(orders, pageSize: 3);
var firstLarge = new OrderHistory(source).First(order => order.Total > 500m);

DemoConsole.Info("Found", $"Order {firstLarge.Id}");
DemoConsole.Info("Pages loaded", $"{source.PagesLoaded} of 3");
Console.WriteLine();

DemoConsole.Section("The same with yield return");

source = new SimulatedOrderSource(orders, pageSize: 3);
firstLarge = new OrderHistoryWithYield(source).First(order => order.Total > 500m);

DemoConsole.Info("Found", $"Order {firstLarge.Id}");
DemoConsole.Info("Pages loaded", $"{source.PagesLoaded} of 3");
Console.WriteLine();

DemoConsole.Section("Careful: every loop starts again");

source = new SimulatedOrderSource(orders, pageSize: 3);
var history = new OrderHistory(source);

DemoConsole.Info("Number of orders", history.Count());
DemoConsole.Info("Highest total", Text(history.Max(order => order.Total)));
DemoConsole.Info("Pages loaded", source.PagesLoaded);
DemoConsole.Note("Two questions, so all 3 pages were loaded twice. ToList() would load them once.");

DemoConsole.WaitForExit();

static string Text(IFormattable value) => value.ToString(value is decimal ? "F2" : null, CultureInfo.InvariantCulture);
