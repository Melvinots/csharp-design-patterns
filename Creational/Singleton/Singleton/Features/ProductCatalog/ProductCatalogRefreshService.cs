using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Singleton.Features.ProductCatalog.Interfaces;

namespace Singleton.Features.ProductCatalog
{
    public sealed class ProductCatalogRefreshService : BackgroundService
    {
        private readonly IProductCatalog _catalog;
        private readonly ProductCatalogOptions _options;
        private readonly ILogger<ProductCatalogRefreshService> _logger;

        public ProductCatalogRefreshService(
            IProductCatalog catalog,
            IOptions<ProductCatalogOptions> options,
            ILogger<ProductCatalogRefreshService> logger)
        {
            _catalog = catalog;
            _options = options.Value;
            _logger = logger;
        }

        /// <summary>
        /// Warm-up. Runs before the host reports "started" (and, in ASP.NET Core, before the server
        /// accepts requests), so nobody can read an empty catalog. If the first load fails the
        /// app fails to start: an empty catalog would silently report every product as missing.
        /// </summary>
        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            await _catalog.RefreshAsync(cancellationToken);
            _logger.LogInformation("Product catalog loaded.");

            await base.StartAsync(cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(_options.RefreshInterval);

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await TryRefreshAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Application is shutting down.
            }
        }

        private async Task TryRefreshAsync(CancellationToken ct)
        {
            try
            {
                await _catalog.RefreshAsync(ct);
                _logger.LogInformation("Product catalog refreshed.");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // The catalog keeps serving its last good snapshot; try again next tick.
                _logger.LogError(ex, "Failed to refresh product catalog; keeping the previous data.");
            }
        }
    }
}
