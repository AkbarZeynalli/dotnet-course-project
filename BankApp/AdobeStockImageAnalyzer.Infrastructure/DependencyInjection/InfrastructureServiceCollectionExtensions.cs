using AdobeStockImageAnalyzer.Application.Interfaces;
using AdobeStockImageAnalyzer.Infrastructure.Analysis;
using AdobeStockImageAnalyzer.Infrastructure.FileSystem;
using AdobeStockImageAnalyzer.Infrastructure.ImageProcessing;
using AdobeStockImageAnalyzer.Infrastructure.Reports;
using Microsoft.Extensions.DependencyInjection;

namespace AdobeStockImageAnalyzer.Infrastructure.DependencyInjection;

/// <summary>
/// Central registration point for infrastructure-layer services and adapters.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Image processing + rule-based analyzer.
        services.AddSingleton<ImageSharpImageQualityAnalyzer>();
        services.AddScoped<IImageAnalyzer, RuleBasedImageAnalyzer>();

        // File system + reporting.
        services.AddScoped<IImageOrganizer, FileSystemImageOrganizer>();
        services.AddScoped<IReportExporter, JsonReportExporter>();

        return services;
    }
}

