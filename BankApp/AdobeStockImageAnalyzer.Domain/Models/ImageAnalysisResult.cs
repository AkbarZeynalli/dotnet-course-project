using AdobeStockImageAnalyzer.Domain.Enums;

namespace AdobeStockImageAnalyzer.Domain.Models;

/// <summary>
/// Final analysis result for a single image, including metrics, decision, and human-readable notes.
/// </summary>
public sealed class ImageAnalysisResult
{
    public required string FilePath { get; init; }

    /// <summary>
    /// Overall rule-based score in range [0, 100].
    /// </summary>
    public double Score { get; init; }

    /// <summary>
    /// Confidence associated with the final decision in range [0, 1].
    /// </summary>
    public double Confidence { get; init; }

    /// <summary>
    /// Predicted Adobe Stock acceptance decision.
    /// </summary>
    public AdobeStockDecision Decision { get; init; }

    /// <summary>
    /// Detailed metrics that contributed to the final score.
    /// </summary>
    public required ImageQualityMetrics Metrics { get; init; }

    /// <summary>
    /// Short textual reasons that explain why the image was accepted or rejected.
    /// These are intended for human interpretation in reports.
    /// </summary>
    public IReadOnlyCollection<string> Reasons { get; init; } = Array.Empty<string>();
}

