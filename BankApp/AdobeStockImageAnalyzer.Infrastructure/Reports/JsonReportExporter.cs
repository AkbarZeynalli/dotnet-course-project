using System.Text.Json;
using System.Text.Json.Serialization;
using AdobeStockImageAnalyzer.Application.Interfaces;
using AdobeStockImageAnalyzer.Domain.Models;
using Microsoft.Extensions.Logging;

namespace AdobeStockImageAnalyzer.Infrastructure.Reports;

/// <summary>
/// Exports detailed per-image analysis results into a single JSON file.
/// </summary>
public sealed class JsonReportExporter : IReportExporter
{
    private readonly ILogger<JsonReportExporter> _logger;
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public JsonReportExporter(ILogger<JsonReportExporter> logger)
    {
        _logger = logger;
    }

    public async Task<string> ExportAsync(
        IReadOnlyCollection<ImageAnalysisResult> results,
        string outputFolder,
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(outputFolder))
        {
            Directory.CreateDirectory(outputFolder);
        }

        var fileName = $"analysis_results_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json";
        var reportPath = Path.Combine(outputFolder, fileName);

        await using var stream = File.Create(reportPath);
        await JsonSerializer.SerializeAsync(stream, results, SerializerOptions, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Exported JSON analysis report to {ReportPath}.", reportPath);

        return reportPath;
    }
}

