using AdobeStockImageAnalyzer.Domain.Models;

namespace AdobeStockImageAnalyzer.Application.Interfaces;

/// <summary>
/// Orchestrates batch analysis of a folder of images and coordinates progress reporting.
/// </summary>
public interface IImageBatchAnalyzer
{
    /// <summary>
    /// Analyze all supported images within the specified folder.
    /// </summary>
    /// <param name="inputFolder">Folder containing source images.</param>
    /// <param name="outputRootFolder">
    /// Root folder where result subfolders (such as Accepted_Images and Rejected_Images) and reports are created.
    /// If null, the input folder is used as the root.
    /// </param>
    /// <param name="progress">
    /// Optional progress callback receiving values in range [0, 1] representing overall batch progress.
    /// </param>
    /// <param name="cancellationToken">Cancellation token for cooperative cancellation.</param>
    Task<IReadOnlyList<ImageAnalysisResult>> AnalyzeFolderAsync(
        string inputFolder,
        string? outputRootFolder = null,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);
}

