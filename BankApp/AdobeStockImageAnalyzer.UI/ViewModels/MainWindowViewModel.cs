using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using AdobeStockImageAnalyzer.Application.Interfaces;
using AdobeStockImageAnalyzer.Domain.Enums;
using AdobeStockImageAnalyzer.Domain.Models;
using Microsoft.Extensions.Logging;

namespace AdobeStockImageAnalyzer.UI.ViewModels;

/// <summary>
/// Main view-model implementing the UI workflow for analyzing and organizing Adobe Stock images.
/// </summary>
public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly IImageBatchAnalyzer _batchAnalyzer;
    private readonly ILogger<MainWindowViewModel> _logger;

    private string _selectedFolder = string.Empty;
    private double _progress;
    private string _statusMessage = "Select a folder to begin.";
    private bool _isAnalyzing;
    private CancellationTokenSource? _cancellationTokenSource;

    public MainWindowViewModel(IImageBatchAnalyzer batchAnalyzer, ILogger<MainWindowViewModel> logger)
    {
        _batchAnalyzer = batchAnalyzer;
        _logger = logger;

        BrowseFolderCommand = new RelayCommand(_ => BrowseForFolder(), _ => !IsAnalyzing);
        AnalyzeCommand = new RelayCommand(_ => _ = AnalyzeAsync(), _ => CanAnalyze);
        CancelCommand = new RelayCommand(_ => Cancel(), _ => IsAnalyzing);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string SelectedFolder
    {
        get => _selectedFolder;
        set
        {
            if (SetField(ref _selectedFolder, value))
            {
                OnPropertyChanged(nameof(CanAnalyze));
                RaiseCommandCanExecuteChanged();
            }
        }
    }

    public double Progress
    {
        get => _progress;
        private set => SetField(ref _progress, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetField(ref _statusMessage, value);
    }

    public bool IsAnalyzing
    {
        get => _isAnalyzing;
        private set
        {
            if (SetField(ref _isAnalyzing, value))
            {
                OnPropertyChanged(nameof(CanAnalyze));
                RaiseCommandCanExecuteChanged();
            }
        }
    }

    public bool CanAnalyze => !IsAnalyzing && Directory.Exists(SelectedFolder);

    public ObservableCollection<ImageResultViewModel> Results { get; } = new();

    public ICommand BrowseFolderCommand { get; }
    public ICommand AnalyzeCommand { get; }
    public ICommand CancelCommand { get; }

    private void BrowseForFolder()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select a folder that contains images to analyze.",
            ShowNewFolderButton = false
        };

        var result = dialog.ShowDialog();
        if (result == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            SelectedFolder = dialog.SelectedPath;
            StatusMessage = $"Selected folder: {SelectedFolder}";
            _logger.LogInformation("User selected folder {Folder}.", SelectedFolder);
        }
    }

    private async Task AnalyzeAsync()
    {
        if (!CanAnalyze)
        {
            return;
        }

        IsAnalyzing = true;
        Progress = 0;
        StatusMessage = "Analyzing images...";
        Results.Clear();

        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            var progress = new Progress<double>(p => Progress = p);

            var results = await _batchAnalyzer
                .AnalyzeFolderAsync(SelectedFolder, null, progress, _cancellationTokenSource.Token)
                .ConfigureAwait(false);

            Results.Clear();
            foreach (var r in results)
            {
                Results.Add(new ImageResultViewModel(r));
            }

            StatusMessage = $"Completed analysis of {results.Count} image(s).";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Analysis canceled.";
            _logger.LogWarning("Image analysis was canceled by the user.");
        }
        catch (Exception ex)
        {
            StatusMessage = "An error occurred during analysis. Check logs for details.";
            _logger.LogError(ex, "Unexpected error during image analysis.");
        }
        finally
        {
            IsAnalyzing = false;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    private void Cancel()
    {
        if (!IsAnalyzing)
        {
            return;
        }

        _cancellationTokenSource?.Cancel();
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string? propertyName)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private void RaiseCommandCanExecuteChanged()
    {
        (BrowseFolderCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (AnalyzeCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}

/// <summary>
/// Lightweight view-model projection of <see cref="ImageAnalysisResult" /> for display purposes.
/// </summary>
public sealed class ImageResultViewModel
{
    public ImageResultViewModel(ImageAnalysisResult result)
    {
        FileName = Path.GetFileName(result.FilePath);
        FullPath = result.FilePath;
        Score = result.Score;
        Confidence = result.Confidence;
        Decision = result.Decision;
        Megapixels = result.Metrics.Megapixels;
        Sharpness = result.Metrics.Sharpness;
        Noise = result.Metrics.Noise;
        Exposure = result.Metrics.Exposure;
        ArtifactProbability = result.Metrics.ArtifactProbability;
        NsfwProbability = result.Metrics.NsfwProbability;
        Reasons = string.Join(Environment.NewLine, result.Reasons);
    }

    public string FileName { get; }
    public string FullPath { get; }
    public double Score { get; }
    public double Confidence { get; }
    public AdobeStockDecision Decision { get; }
    public double Megapixels { get; }
    public double Sharpness { get; }
    public double Noise { get; }
    public double Exposure { get; }
    public double ArtifactProbability { get; }
    public double NsfwProbability { get; }
    public string Reasons { get; }
}

