using AdobeStockImageAnalyzer.Domain.Models;

namespace AdobeStockImageAnalyzer.Application.Interfaces;

/// <summary>
/// Serializes image analysis results into a machine-readable report, such as JSON.
/// </summary>
public interface IReportExporter
{
    /// <summary>
    /// Export the provided results to a report file and return the path of the generated file.
    /// </summary>
    /// <param name="results">Per-image analysis results.</param>
    /// <param name="outputFolder">Destination folder for the report.</param>
    /// <param name="cancellationToken">Cancellation token for cooperative cancellation.</param>
    Task<string> ExportAsync(
        IReadOnlyCollection<ImageAnalysisResult> results,
        string outputFolder,
        CancellationToken cancellationToken = default);
}

