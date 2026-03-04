using AdobeStockImageAnalyzer.Domain.Models;

namespace AdobeStockImageAnalyzer.Application.Interfaces;

/// <summary>
/// Abstraction over the image-level AI model or rule-based engine.
/// It produces a single <see cref="ImageAnalysisResult" /> per image.
/// </summary>
public interface IImageAnalyzer
{
    /// <summary>
    /// Analyze a single image and return a detailed analysis result.
    /// </summary>
    /// <param name="imagePath">Full file system path of the image.</param>
    /// <param name="cancellationToken">Cancellation token for cooperative cancellation.</param>
    Task<ImageAnalysisResult> AnalyzeAsync(string imagePath, CancellationToken cancellationToken = default);
}

