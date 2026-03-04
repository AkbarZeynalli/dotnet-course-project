using AdobeStockImageAnalyzer.Application.Interfaces;
using AdobeStockImageAnalyzer.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AdobeStockImageAnalyzer.Application.DependencyInjection;

/// <summary>
/// Extension methods for registering application-layer services with the DI container.
/// </summary>
public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Application layer wiring lives here to keep composition out of UI/Infrastructure.
        services.AddScoped<IImageBatchAnalyzer, ImageBatchAnalyzer>();

        return services;
    }
}

