using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Singleton.Data;
using Singleton.Features.ProductCatalog;
using Singleton.Features.ProductCatalog.Interfaces;
using Singleton.Features.ProductCatalog.Services;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

// Bad configuration fails at startup, not at 3 a.m. on the first refresh.
builder.Services.AddOptions<ProductCatalogOptions>()
    .Bind(builder.Configuration.GetSection(ProductCatalogOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// A factory (not a scoped DbContext) so singletons can create short-lived contexts safely.
builder.Services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddSingleton<IProductLoader, EfProductLoader>();
builder.Services.AddSingleton<IProductCatalog, InMemoryProductCatalog>();
builder.Services.AddHostedService<ProductCatalogRefreshService>();

using var host = builder.Build();

await DatabaseInitializer.InitializeAsync(host.Services);

await host.RunAsync();
