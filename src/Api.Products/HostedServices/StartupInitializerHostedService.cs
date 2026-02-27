using Api.Products.Handlers;
using Api.Products.Models.Commands;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Api.Products.HostedServices;

public class StartupInitializerHostedService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<StartupInitializerHostedService> _logger;

    public StartupInitializerHostedService(
        IServiceProvider serviceProvider,
        ILogger<StartupInitializerHostedService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Startup initialization started.");

        using var scope = _serviceProvider.CreateScope();
        var sp = scope.ServiceProvider;

        var env = sp.GetRequiredService<IHostEnvironment>();

        if (env.IsDevelopment())
        {
            _logger.LogInformation("Development environment detected. Seeding Strapi products...");

            var productSeeder = sp.GetRequiredService<SeedStrapiProductsCommandHandler>();
            await productSeeder.Handle(new SeedStrapiProductsCommand(), cancellationToken);

            _logger.LogInformation("Strapi product seeding completed.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogInformation("Synchronizing product vector storage...");

        var syncProductVectorStorage =
            sp.GetRequiredService<SyncProductVectorStorageCommandHandler>();

        await syncProductVectorStorage.Handle(new SyncProductVectorStorageCommand(), cancellationToken);

        _logger.LogInformation("Product vector storage synchronization completed.");
        _logger.LogInformation("Startup initialization finished successfully.");
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Application is shutting down.");
        return Task.CompletedTask;
    }
}