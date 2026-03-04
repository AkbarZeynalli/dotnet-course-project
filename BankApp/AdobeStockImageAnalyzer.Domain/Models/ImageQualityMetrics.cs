namespace AdobeStockImageAnalyzer.Domain.Models;

/// <summary>
/// Encapsulates low-level technical and aesthetic measurements extracted from an image.
/// These metrics are used by higher-level scoring logic to estimate Adobe Stock acceptance.
/// </summary>
public sealed class ImageQualityMetrics
{
    /// <summary>
    /// Normalized sharpness score in range [0, 1], where higher is sharper.
    /// </summary>
    public double Sharpness { get; init; }

    /// <summary>
    /// Normalized noise level in range [0, 1], where higher means more noise.
    /// </summary>
    public double Noise { get; init; }

    /// <summary>
    /// Normalized exposure score in range [0, 1], where values near 0.5 are best.
    /// </summary>
    public double Exposure { get; init; }

    /// <summary>
    /// Image resolution in megapixels.
    /// </summary>
    public double Megapixels { get; init; }

    /// <summary>
    /// Heuristic probability of visible compression or rendering artifacts in range [0, 1].
    /// </summary>
    public double ArtifactProbability { get; init; }

    /// <summary>
    /// Heuristic probability of NSFW content in range [0, 1].
    /// This is a placeholder and should not be treated as a robust NSFW classifier.
    /// </summary>
    public double NsfwProbability { get; init; }
}

