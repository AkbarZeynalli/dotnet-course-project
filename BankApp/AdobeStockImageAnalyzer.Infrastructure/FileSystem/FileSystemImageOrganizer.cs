using AdobeStockImageAnalyzer.Application.Interfaces;
using AdobeStockImageAnalyzer.Domain.Enums;
using AdobeStockImageAnalyzer.Domain.Models;
using Microsoft.Extensions.Logging;

namespace AdobeStockImageAnalyzer.Infrastructure.FileSystem;

/// <summary>
/// Moves analyzed images into Accepted_Images and Rejected_Images subfolders.
/// </summary>
public sealed class FileSystemImageOrganizer : IImageOrganizer
{
    public const string AcceptedFolderName = "Accepted_Images";
    public const string RejectedFolderName = "Rejected_Images";

    private readonly ILogger<FileSystemImageOrganizer> _logger;

    public FileSystemImageOrganizer(ILogger<FileSystemImageOrganizer> logger)
    {
        _logger = logger;
    }

    public async Task OrganizeAsync(
        IReadOnlyCollection<ImageAnalysisResult> results,
        string rootFolder,
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(rootFolder))
        {
            Directory.CreateDirectory(rootFolder);
        }

        var acceptedFolder = Path.Combine(rootFolder, AcceptedFolderName);
        var rejectedFolder = Path.Combine(rootFolder, RejectedFolderName);

        Directory.CreateDirectory(acceptedFolder);
        Directory.CreateDirectory(rejectedFolder);

        foreach (var result in results)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sourcePath = result.FilePath;
            if (!File.Exists(sourcePath))
            {
                _logger.LogWarning("Source image {File} no longer exists, skipping move.", sourcePath);
                continue;
            }

            var fileName = Path.GetFileName(sourcePath);
            var destinationFolder = result.Decision == AdobeStockDecision.LikelyAccepted
                ? acceptedFolder
                : rejectedFolder;

            var destinationPath = Path.Combine(destinationFolder, fileName);

            // Ensure we do not overwrite existing files silently; append numeric suffix if needed.
            destinationPath = EnsureUniquePath(destinationPath);

            _logger.LogDebug(
                "Moving image {Source} to {Destination} based on decision {Decision}.",
                sourcePath,
                destinationPath,
                result.Decision);

            await MoveFileAsync(sourcePath, destinationPath, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task MoveFileAsync(string source, string destination, CancellationToken cancellationToken)
    {
        // Implement move as copy + delete to allow cancellation and overwrite handling.
        await using (var sourceStream = File.Open(source, FileMode.Open, FileAccess.Read, FileShare.Read))
        await using (var destinationStream = File.Create(destination))
        {
            await sourceStream.CopyToAsync(destinationStream, cancellationToken).ConfigureAwait(false);
        }

        File.Delete(source);
    }

    private static string EnsureUniquePath(string path)
    {
        if (!File.Exists(path))
        {
            return path;
        }

        var directory = Path.GetDirectoryName(path) ?? string.Empty;
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);

        var counter = 1;
        string candidate;

        do
        {
            var suffix = $"_{counter++}";
            candidate = Path.Combine(directory, fileNameWithoutExtension + suffix + extension);
        } while (File.Exists(candidate));

        return candidate;
    }
}

