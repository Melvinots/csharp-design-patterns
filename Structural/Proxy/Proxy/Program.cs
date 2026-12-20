using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Proxy.Interfaces;
using Proxy.Models;
using Proxy.Services;
using Shared;

var builder = Host.CreateApplicationBuilder(args);

// In ASP.NET Core CurrentUser comes from HttpContext.User. Here the demo sets it before each request.
var currentUser = new CurrentUser("Melvin", "Finance");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped(_ => currentUser);

// The provider hands out proxies, never raw documents.
builder.Services.AddScoped<IDocumentProvider, DocumentProvider>();

// What the proxy uses behind the scenes.
builder.Services.AddScoped<IDocumentCatalog, SimulatedDocumentCatalog>();
builder.Services.AddScoped<IDocumentStorage, SimulatedDocumentStorage>();
builder.Services.AddScoped<IAccessPolicy, FinanceAccessPolicy>();
builder.Services.AddScoped<IAuditLog, ConsoleAuditLog>();

using var host = builder.Build();

DemoConsole.Title("Proxy Pattern: Protected Document Demo");

var scenarios = new (CurrentUser User, int DocumentId, int Reads, string Description)[]
{
    (new("Melvin", "Finance"), 101, 2, "Finance user reads a report twice (one download)"),
    (new("Jamie", "Support"), 101, 1, "Support user is denied (nothing downloaded)"),
    (new("Melvin", "Finance"), 999, 1, "Document that does not exist")
};

foreach (var (user, documentId, reads, description) in scenarios)
{
    currentUser = user;

    // One scope per request, as in a web app.
    using var scope = host.Services.CreateScope();
    var provider = scope.ServiceProvider.GetRequiredService<IDocumentProvider>();

    DemoConsole.Section($"{user.Name} ({user.Role}): {description}");

    var document = await provider.GetAsync(documentId);

    if (document is null)
    {
        DemoConsole.Failure($"Document #{documentId} not found");
        Console.WriteLine();
        continue;
    }

    try
    {
        for (var i = 1; i <= reads; i++)
        {
            var content = await document.GetContentAsync();
            DemoConsole.Success($"Read {i}: {document.Title}: {content}");
        }
    }
    catch (UnauthorizedAccessException ex)
    {
        DemoConsole.Failure(ex.Message);
    }

    Console.WriteLine();
}

DemoConsole.WaitForExit();