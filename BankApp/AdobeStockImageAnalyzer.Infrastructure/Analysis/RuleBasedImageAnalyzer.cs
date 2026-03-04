using AdobeStockImageAnalyzer.Application.Interfaces;
using AdobeStockImageAnalyzer.Domain.Enums;
using AdobeStockImageAnalyzer.Domain.Models;
using Microsoft.Extensions.Logging;

namespace AdobeStockImageAnalyzer.Infrastructure.Analysis;

/// <summary>
/// Fallback implementation used when no trained ML/ONNX model is available.
/// It combines simple, interpretable rules into a 0-100 score and decision.
/// </summary>
public sealed class RuleBasedImageAnalyzer : IImageAnalyzer
{
    private readonly ImageProcessing.ImageSharpImageQualityAnalyzer _qualityAnalyzer;
    private readonly ILogger<RuleBasedImageAnalyzer> _logger;

    public RuleBasedImageAnalyzer(
        ImageProcessing.ImageSharpImageQualityAnalyzer qualityAnalyzer,
        ILogger<RuleBasedImageAnalyzer> logger)
    {
        _qualityAnalyzer = qualityAnalyzer;
        _logger = logger;
    }

    public async Task<ImageAnalysisResult> AnalyzeAsync(string imagePath, CancellationToken cancellationToken = default)
    {
        var metrics = await _qualityAnalyzer.AnalyzeAsync(imagePath, cancellationToken).ConfigureAwait(false);

        var reasons = new List<string>();
        double score = 0;

        // 1) Resolution: Adobe Stock requires at least ~4MP for photos.
        if (metrics.Megapixels < 4.0)
        {
            reasons.Add($"Low resolution: {metrics.Megapixels:F2} MP (minimum recommended is 4 MP).");
            score -= 25;
        }
        else
        {
            score += Math.Min((metrics.Megapixels - 4.0) * 2.5, 15); // Cap bonus to avoid over-weighting huge files.
        }

        // 2) Sharpness.
        if (metrics.Sharpness < 0.08)
        {
            reasons.Add("Image appears very soft / out of focus.");
            score -= 30;
        }
        else if (metrics.Sharpness < 0.16)
        {
            reasons.Add("Image could be sharper.");
            score += 5;
        }
        else
        {
            score += 20;
        }

        // 3) Noise.
        if (metrics.Noise > 0.6)
        {
            reasons.Add("High noise level; likely aggressive ISO or heavy cropping.");
            score -= 25;
        }
        else if (metrics.Noise > 0.35)
        {
            reasons.Add("Noticeable noise present.");
            score -= 10;
        }
        else
        {
            score += 10;
        }

        // 4) Exposure.
        if (metrics.Exposure < 0.4)
        {
            reasons.Add("Image appears underexposed.");
            score -= 10;
        }
        else if (metrics.Exposure > 0.8)
        {
            reasons.Add("Image appears overexposed or washed out.");
            score -= 10;
        }
        else
        {
            score += 10;
        }

        // 5) Artifacts.
        if (metrics.ArtifactProbability > 0.6)
        {
            reasons.Add("Visible compression or rendering artifacts detected.");
            score -= 20;
        }
        else if (metrics.ArtifactProbability > 0.3)
        {
            reasons.Add("Possible compression artifacts.");
            score -= 5;
        }

        // 6) NSFW placeholder.
        if (metrics.NsfwProbability > 0.5)
        {
            reasons.Add("Potential NSFW content detected (placeholder heuristic).");
            score -= 35;
        }
        else if (metrics.NsfwProbability > 0.2)
        {
            reasons.Add("Some skin-tone dominance detected; review for potential NSFW compliance.");
            score -= 10;
        }

        // Normalize into [0, 100].
        // Start from a neutral base score of 60 and clamp final value.
        var finalScore = Math.Clamp(60 + score, 0, 100);

        AdobeStockDecision decision;
        double confidence;

        if (finalScore >= 85)
        {
            decision = AdobeStockDecision.LikelyAccepted;
            confidence = 0.9;
        }
        else if (finalScore >= 75)
        {
            decision = AdobeStockDecision.LikelyAccepted;
            confidence = 0.75;
        }
        else if (finalScore >= 60)
        {
            decision = AdobeStockDecision.LikelyRejected;
            confidence = 0.55;
        }
        else
        {
            decision = AdobeStockDecision.LikelyRejected;
            confidence = 0.85;
        }

        if (finalScore >= 75 && metrics.NsfwProbability < 0.5 && metrics.Megapixels >= 4.0)
        {
            reasons.Add("Overall quality appears suitable for stock usage.");
        }

        _logger.LogDebug(
            "Rule-based analysis for {File}: score={Score:F1}, decision={Decision}, mp={MP:F2}, sharp={Sharp:F3}, noise={Noise:F3}, exp={Exp:F3}, art={Art:F3}, nsfw={Nsfw:F3}",
            imagePath,
            finalScore,
            decision,
            metrics.Megapixels,
            metrics.Sharpness,
            metrics.Noise,
            metrics.Exposure,
            metrics.ArtifactProbability,
            metrics.NsfwProbability);

        return new ImageAnalysisResult
        {
            FilePath = imagePath,
            Score = finalScore,
            Confidence = confidence,
            Decision = decision,
            Metrics = metrics,
            Reasons = reasons
        };
    }
}

