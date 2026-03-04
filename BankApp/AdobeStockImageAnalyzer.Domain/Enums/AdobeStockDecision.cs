namespace AdobeStockImageAnalyzer.Domain.Enums;

/// <summary>
/// High-level prediction representing how likely Adobe Stock is to accept a submission.
/// </summary>
public enum AdobeStockDecision
{
    Unknown = 0,
    LikelyRejected = 1,
    LikelyAccepted = 2
}

