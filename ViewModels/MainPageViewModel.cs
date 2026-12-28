using CommunityToolkit.Mvvm.ComponentModel;
using PDFCombiner.Core;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PDFCombiner.ViewModels;

public sealed partial class MainPageViewModel : ObservableObject
{
    public Labels Labels => Labels.Current;
    public ObservableCollection<SourceRow> Files { get; } = [];

    [ObservableProperty] public partial string Status { get; set; } = "";
    [ObservableProperty] public partial bool CanSave { get; private set; }
    public bool CanOpen => SavedPath != null;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanOpen))]
    public partial string? SavedPath { get; private set; }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsIdle), nameof(IsBusy))]
    public partial bool IsImporting { get; private set; }
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsIdle), nameof(IsBusy), nameof(CanEditFiles))]
    public partial bool IsSaving { get; private set; }
    public bool IsBusy => IsImporting || IsSaving;
    public bool IsIdle => !IsBusy;
    public bool CanEditFiles => !IsSaving;
    [ObservableProperty] public partial bool CanStop { get; private set; } = true;
    [ObservableProperty] public partial bool IsIndeterminate { get; private set; }
    [ObservableProperty] public partial double BatchProgress { get; private set; }

    public async Task SaveAsync(string path)
    {
        if (!IsIdle || !CanSave) return;
        var sources = ReadySources.ToArray();
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        current = cancellation;
        SavedPath = null;
        CanSave = false;
        BatchProgress = 0;
        IsIndeterminate = true;
        IsSaving = true;
        Status = Labels.Creating;
        try
        {
            var progress = new Progress<int?>(percent =>
            {
                if (current != cancellation || token.IsCancellationRequested) return;
                IsIndeterminate = !percent.HasValue;
                if (percent.HasValue) BatchProgress = percent.Value / 100d;
            });
            var fileProgress = new Progress<SourceProgress?>(file =>
            {
                if (current != cancellation || token.IsCancellationRequested) return;
                Status = file is { } source
                    ? $"{source.Number} / {source.Total}   {Labels.Creating}   {source.Name}"
                    : Labels.Creating;
            });
            await Task.Run(() => PdfSource.CombineAsync(sources, path, progress, token, fileProgress), token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return;
        }
        finally
        {
            current = null;
            IsSaving = false;
            CanStop = true;
            IsIndeterminate = false;
            Refresh();
        }
        MarkSaved(path);
    }

    private void MarkSaved(string path)
    {
        SavedPath = path;
        Status = string.Format(Labels.Current.Saved, path);
    }

    public bool IsEmpty => !HasFiles;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsEmpty))] public partial bool HasFiles { get; private set; }

    public MainPageViewModel()
    {
        Files.CollectionChanged += (_, _) => Refresh();
        Refresh();
    }

    private CancellationTokenSource? current;
    private bool stop;

    public void Skip() => current?.Cancel();

    public void Stop()
    {
        if (IsSaving)
        {
            CanStop = false;
            IsIndeterminate = true;
            Status = Labels.Stopping;
            current?.Cancel();
            return;
        }
        stop = true;
        Skip();
    }

    public Task<List<string>> ImportAsync(IEnumerable<string> paths, ConversionOptions options) =>
        LoadAsync(paths.Select(path => new SourceRow(path, Refresh)).ToArray(), options, true);

    public IEnumerable<PdfSource> ReadySources => Files.Where(row => row.IsReady).Select(row => row.Source!);

    public Task<List<string>> ReloadAsync(ConversionOptions options) =>
        LoadAsync(Files.Where(row => row.ShouldRetry(options)).ToArray(), options, false);

    private async Task<List<string>> LoadAsync(SourceRow[] rows, ConversionOptions options, bool append)
    {
        var errors = new List<string>();
        if (rows.Length == 0) return errors;
        stop = false;
        IsImporting = true;
        CanSave = false;
        SavedPath = null;
        BatchProgress = 0;
        try
        {
            foreach (var row in rows)
            {
                row.Queue(options);
                if (append) Files.Add(row);
            }

            // Serialize Office automation and keep the original file order.
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                if (stop)
                {
                    row.MarkUnloaded();
                    continue;
                }
                using var cancellation = new CancellationTokenSource();
                current = cancellation;
                var token = cancellation.Token;
                int number = i + 1;
                bool active = true;
                void SetStage(ImportStage stage)
                {
                    if (!active || token.IsCancellationRequested) return;
                    string message;
                    if (stage.TargetFormat is string format)
                    {
                        row.Stage = string.Format(Labels.ConvertingStage, format);
                        message = string.Format(Labels.Converting, row.Name, format);
                    }
                    else
                    {
                        row.Stage = Labels.ReadingStage;
                        message = string.Format(Labels.Reading, row.Name);
                    }
                    Status = $"{number} / {rows.Length}   {message}";
                }

                SetStage(ImportStage.Reading);
                var progress = new Progress<ImportStage>(SetStage);
                try
                {
                    var work = Task.Run(() => PdfSource.OpenAsync(row.FilePath, options, progress, token), token);
                    // Office calls cannot always be interrupted. The worker owns and cleans up its temporary files.
                    var source = await work.WaitAsync(token);
                    token.ThrowIfCancellationRequested();
                    row.Complete(source);
                }
                catch (Exception ex)
                {
                    if (token.IsCancellationRequested || !append) row.MarkUnloaded();
                    else Files.Remove(row);
                    if (!token.IsCancellationRequested) errors.Add($"{row.Name} — {ex.Message}");
                }
                active = false;
                current = null;
                BatchProgress = (double)number / rows.Length;
            }
        }
        finally
        {
            current = null;
            IsImporting = false;
            Refresh();
        }
        return errors;
    }

    public void UpdateLanguage()
    {
        OnPropertyChanged(nameof(Labels));
        foreach (var row in Files) row.UpdateLanguage();
        if (SavedPath is string path) MarkSaved(path);
        else Refresh();
    }

    public void Refresh()
    {
        SavedPath = null;
        HasFiles = Files.Count > 0;
        if (IsBusy) return;
        var invalid = Files.FirstOrDefault(row => row.Error != null);
        int ready = Files.Count(row => row.IsReady);
        CanSave = ready > 0 && invalid == null;
        Status = invalid != null
            ? $"«{invalid.Name}» — {invalid.Error}"
            : string.Format(Labels.Current.Summary, ready, Files.Sum(row => row.Count));
    }
}

public sealed partial class SourceRow(string filePath, Action refresh) : ObservableObject
{
    public Labels Labels => Labels.Current;
    public string FilePath { get; } = filePath;
    public string Name => Path.GetFileName(FilePath);
    public PdfSource? Source { get; private set; }
    public int Count { get; private set; }
    private ConversionOptions lastOptions;
    public bool CanRemove => !IsPending;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanRemove))]
    public partial bool IsPending { get; private set; }
    [ObservableProperty]
    public partial bool IsReady { get; private set; }
    [ObservableProperty] public partial string Stage { get; set; } = "";
    [ObservableProperty] public partial string Pages { get; private set; } = "";
    public bool HasError => Error != null;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; private set; }
    [ObservableProperty] public partial string Selection { get; set; } = "";

    public bool ShouldRetry(ConversionOptions options) =>
        !IsReady && !IsPending && PdfSource.LoadMethodChanged(FilePath, lastOptions, options);

    public void MarkUnloaded()
    {
        Stage = Labels.NotLoaded;
        IsPending = false;
    }

    public void Queue(ConversionOptions options)
    {
        lastOptions = options;
        IsPending = true;
        IsReady = false;
        Source = null;
        Count = 0;
        Stage = Labels.Queued;
        Pages = "";
        Error = null;
    }

    public void Complete(PdfSource source)
    {
        Source = source;
        source.Selection = Selection;
        Pages = source.PageCount.ToString();
        Validate();
        Stage = "";
        IsPending = false;
        IsReady = true;
    }

    partial void OnSelectionChanged(string value)
    {
        if (!IsReady) return;
        Source!.Selection = value;
        Validate();
        refresh();
    }

    public void UpdateLanguage()
    {
        OnPropertyChanged(nameof(Labels));
        if (!IsPending && !IsReady) Stage = Labels.NotLoaded;
        if (HasError) Validate();
    }

    private void Validate()
    {
        try
        {
            Count = Source!.SelectedPages().Count();
            Error = null;
        }
        catch (FormatException ex)
        {
            Error = ex.Message;
        }
    }
}
