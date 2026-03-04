using AdobeStockImageAnalyzer.Domain.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace AdobeStockImageAnalyzer.Infrastructure.ImageProcessing;

/// <summary>
/// Uses ImageSharp to extract simple, rule-friendly metrics such as sharpness,
/// noise, exposure and resolution for an image file.
/// </summary>
public sealed class ImageSharpImageQualityAnalyzer
{
    /// <summary>
    /// Analyze the specified image and compute basic quality metrics.
    /// </summary>
    public async Task<ImageQualityMetrics> AnalyzeAsync(string imagePath, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(imagePath);
        using var image = await Image.LoadAsync<Rgba32>(stream, cancellationToken).ConfigureAwait(false);

        var megapixels = (image.Width * image.Height) / 1_000_000d;

        // Sharpness heuristic: average magnitude of the Sobel gradient.
        var sharpness = ComputeSharpness(image);

        // Noise heuristic: variance of luminance after light blur.
        var noise = ComputeNoise(image);

        // Exposure heuristic: how close the average luminance is to a mid-tone target.
        var exposure = ComputeExposure(image);

        // Artifact heuristic: rough proxy based on local contrast extremes.
        var artifactProbability = ComputeArtifactProbability(image);

        // NSFW heuristic: placeholder based on file name and dominant skin-like colors.
        var nsfwProbability = ComputeNsfwProbability(imagePath, image);

        return new ImageQualityMetrics
        {
            Sharpness = Clamp01(sharpness),
            Noise = Clamp01(noise),
            Exposure = Clamp01(exposure),
            Megapixels = megapixels,
            ArtifactProbability = Clamp01(artifactProbability),
            NsfwProbability = Clamp01(nsfwProbability)
        };
    }

    private static double ComputeSharpness(Image<Rgba32> image)
    {
        using var clone = image.CloneAs<Rgba32>();
        clone.Mutate(ctx => ctx.DetectEdges()); // Sobel filter under the hood.

        double sum = 0;
        long count = 0;

        clone.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (var x = 0; x < row.Length; x++)
                {
                    var pixel = row[x];
                    var magnitude = (pixel.R + pixel.G + pixel.B) / (3.0 * 255.0);
                    sum += magnitude;
                    count++;
                }
            }
        });

        if (count == 0)
        {
            return 0;
        }

        // Typical photographs will sit somewhere between 0.1 and 0.4 with this heuristic.
        return sum / count;
    }

    private static double ComputeNoise(Image<Rgba32> image)
    {
        using var clone = image.CloneAs<Rgba32>();
        clone.Mutate(ctx => ctx.GaussianBlur(1));

        var (mean, variance) = ComputeLuminanceStats(clone);

        // Higher variance in blurred image is often a sign of noise.
        var normalizedVariance = variance / (mean * mean + 1e-6);
        return Math.Min(normalizedVariance / 4.0, 1.0);
    }

    private static double ComputeExposure(Image<Rgba32> image)
    {
        var (mean, _) = ComputeLuminanceStats(image);

        // Ideal mean luminance for stock-like exposure is roughly mid-tone (0.45 - 0.6).
        const double target = 0.52;
        const double tolerance = 0.25; // Acceptable deviation range.

        var delta = Math.Abs(mean - target);
        var score = 1.0 - (delta / tolerance);
        return Math.Clamp(score, 0, 1);
    }

    private static (double Mean, double Variance) ComputeLuminanceStats(Image<Rgba32> image)
    {
        double sum = 0;
        double sumSquares = 0;
        long count = 0;

        image.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (var x = 0; x < row.Length; x++)
                {
                    var p = row[x];
                    var luminance = (0.2126 * p.R + 0.7152 * p.G + 0.0722 * p.B) / 255.0;
                    sum += luminance;
                    sumSquares += luminance * luminance;
                    count++;
                }
            }
        });

        if (count == 0)
        {
            return (0, 0);
        }

        var mean = sum / count;
        var variance = (sumSquares / count) - mean * mean;
        return (mean, Math.Max(variance, 0));
    }

    private static double ComputeArtifactProbability(Image<Rgba32> image)
    {
        using var clone = image.CloneAs<Rgba32>();
        clone.Mutate(ctx => ctx.Resize(new ResizeOptions
        {
            Mode = ResizeMode.Max,
            Size = new Size(256, 256)
        }));

        var (mean, variance) = ComputeLuminanceStats(clone);

        // Heuristic: simultaneously very low and very high local contrasts tend to indicate artifacts.
        var artifactScore = variance * (1.0 - Math.Abs(mean - 0.5) * 2.0);
        return Math.Clamp(artifactScore * 2.0, 0, 1);
    }

    private static double ComputeNsfwProbability(string imagePath, Image<Rgba32> image)
    {
        // This is intentionally simplistic and conservative. It is NOT a real NSFW detector.
        var fileName = Path.GetFileName(imagePath);
        if (fileName.Contains("nsfw", StringComparison.OrdinalIgnoreCase) ||
            fileName.Contains("adult", StringComparison.OrdinalIgnoreCase))
        {
            return 0.8;
        }

        // Rough skin-tone detector based on average hue and saturation.
        double sumR = 0, sumG = 0, sumB = 0;
        long count = 0;

        image.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < accessor.Height; y += 4)
            {
                var row = accessor.GetRowSpan(y);
                for (var x = 0; x < row.Length; x += 4)
                {
                    var p = row[x];
                    sumR += p.R;
                    sumG += p.G;
                    sumB += p.B;
                    count++;
                }
            }
        });

        if (count == 0)
        {
            return 0;
        }

        var avgR = sumR / (255.0 * count);
        var avgG = sumG / (255.0 * count);
        var avgB = sumB / (255.0 * count);

        // Very crude heuristic: skin-like cluster in RGB.
        var isSkinLike = avgR > 0.35 && avgG > 0.2 && avgB < 0.4 && avgR > avgG && avgG > avgB;
        return isSkinLike ? 0.25 : 0.05;
    }

    private static double Clamp01(double value) => Math.Clamp(value, 0, 1);
}

