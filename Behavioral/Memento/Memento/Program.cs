using System.Globalization;
using Memento.Pages;
using Memento.Versions;
using Shared;

DemoConsole.Title("Memento Pattern: Versions of a Product Page");

var page = new ProductPage("Blue T-Shirt", 19.99m);
page.AddTag("cotton");

var history = new VersionHistory(page);

DemoConsole.Section("Save, prepare a sale, save again");

history.Save("Normal page");
ShowPage("The normal page");

page.Rename("SALE! Blue T-Shirt");
page.ApplySale(percentOff: 90m);
page.AddTag("sale");
history.Save("Summer sale");
ShowPage("The sale page");

DemoConsole.Section("Saved versions");

DemoConsole.Table(
    ["Version", "Note", "Summary"],
    history.Versions.Select(version => new[]
    {
        version.Number.ToString(CultureInfo.InvariantCulture),
        version.Note,
        version.Snapshot.Summary
    }));

DemoConsole.Section("The sale is over, and starts again");

history.Restore(1);
ShowPage("Back to version 1");
DemoConsole.Note("2.00 is 10% of 20.00, not of 19.99. Calculating backwards would give the wrong price.");
Console.WriteLine();

history.Restore(2);
ShowPage("Forward to version 2");

DemoConsole.WaitForExit();

void ShowPage(string whatHappened)
{
    DemoConsole.Success(whatHappened);
    DemoConsole.Info("Title", page.Title);
    DemoConsole.Info("Price", page.Price.ToString("F2", CultureInfo.InvariantCulture));
    DemoConsole.Info("Tags", string.Join(", ", page.Tags));
    Console.WriteLine();
}
