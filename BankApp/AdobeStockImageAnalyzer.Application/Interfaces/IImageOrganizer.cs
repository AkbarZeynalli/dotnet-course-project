using AdobeStockImageAnalyzer.Domain.Models;

namespace AdobeStockImageAnalyzer.Application.Interfaces;

/// <summary>
/// Handles file system operations such as creating output folders and moving images
/// into Accepted / Rejected subfolders based on analysis results.
/// </summary>
public interface IImageOrganizer
{
    /// <summary>
    /// Organize analyzed images into Accepted_Images and Rejected_Images folders.
    /// </summary>
    /// <param name="results">Per-image analysis results.</param>
    /// <param name="rootFolder">Root folder under which subfolders are created.</param>
    /// <param name="cancellationToken">Cancellation token for cooperative cancellation.</param>
    Task OrganizeAsync(
        IReadOnlyCollection<ImageAnalysisResult> results,
        string rootFolder,
        CancellationToken cancellationToken = default);
}

