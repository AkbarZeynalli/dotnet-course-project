using AdobeStockImageAnalyzer.Application.Interfaces;
using AdobeStockImageAnalyzer.Domain.Enums;
using AdobeStockImageAnalyzer.Domain.Models;
using Microsoft.Extensions.Logging;

namespace AdobeStockImageAnalyzer.Application.Services;

/// <summary>
/// Coordinates end-to-end analysis of a folder: scoring images, moving them, and exporting a report.
/// </summary>
public sealed class ImageBatchAnalyzer : IImageBatchAnalyzer
{
    private static readonly string[] SupportedExtensions = [".jpg", ".jpeg", ".png", ".bmp", ".tif", ".tiff", ".webp"];

    private readonly IImageAnalyzer _imageAnalyzer;
    private readonly IImageOrganizer _imageOrganizer;
    private readonly IReportExporter _reportExporter;
    private readonly ILogger<ImageBatchAnalyzer> _logger;

    public ImageBatchAnalyzer(
        IImageAnalyzer imageAnalyzer,
        IImageOrganizer imageOrganizer,
        IReportExporter reportExporter,
        ILogger<ImageBatchAnalyzer> logger)
    {
        _imageAnalyzer = imageAnalyzer;
        _imageOrganizer = imageOrganizer;
        _reportExporter = reportExporter;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ImageAnalysisResult>> AnalyzeFolderAsync(
        string inputFolder,
        string? outputRootFolder = null,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputFolder);

        if (!Directory.Exists(inputFolder))
        {
            throw new DirectoryNotFoundException($"Input folder '{inputFolder}' does not exist.");
        }

        var rootFolder = string.IsNullOrWhiteSpace(outputRootFolder)
            ? inputFolder
            : outputRootFolder;

        if (!Directory.Exists(rootFolder))
        {
            Directory.CreateDirectory(rootFolder);
        }

        var imageFiles = Directory
            .EnumerateFiles(inputFolder, "*.*", SearchOption.TopDirectoryOnly)
            .Where(IsSupportedImageFile)
            .ToArray();

        if (imageFiles.Length == 0)
        {
            _logger.LogWarning("No supported image files found in folder {Folder}.", inputFolder);
            progress?.Report(1.0);
            return Array.Empty<ImageAnalysisResult>();
        }

        _logger.LogInformation("Starting analysis of {Count} images in folder {Folder}.", imageFiles.Length, inputFolder);

        var results = new List<ImageAnalysisResult>(imageFiles.Length);

        for (var index = 0; index < imageFiles.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var path = imageFiles[index];

            try
            {
                var result = await _imageAnalyzer.AnalyzeAsync(path, cancellationToken).ConfigureAwait(false);
                results.Add(result);

                _logger.LogInformation(
                    "Analyzed image {File}. Decision: {Decision}. Score: {Score:F1}.",
                    path,
                    result.Decision,
                    result.Score);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Failed to analyze image {File}. Marking as likely rejected.", path);

                results.Add(new ImageAnalysisResult
                {
                    FilePath = path,
                    Score = 0,
                    Confidence = 0,
                    Decision = AdobeStockDecision.LikelyRejected,
                    Metrics = new ImageQualityMetrics(),
                    Reasons = new[] { "Analysis failed due to an internal error." }
                });
            }

            var progressValue = (index + 1d) / imageFiles.Length;
            progress?.Report(progressValue);
        }

        await _imageOrganizer.OrganizeAsync(results, rootFolder, cancellationToken).ConfigureAwait(false);

        var reportPath = await _reportExporter
            .ExportAsync(results, rootFolder, cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation(
            "Completed analysis of {Count} images. Report written to {ReportPath}.",
            results.Count,
            reportPath);

        progress?.Report(1.0);

        return results;
    }

    private static bool IsSupportedImageFile(string path)
    {
        var extension = Path.GetExtension(path);
        return !string.IsNullOrWhiteSpace(extension)
               && SupportedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }
}

