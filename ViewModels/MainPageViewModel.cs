using CommunityToolkit.Mvvm.ComponentModel;
using PDFCombiner.Core;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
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

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsIdle))]
    public partial bool IsImporting { get; private set; }
    public bool IsIdle => !IsImporting;
    [ObservableProperty] public partial double BatchProgress { get; private set; }

    public void MarkSaved(string path)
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

    public Task<List<string>> ImportAsync(IEnumerable<string> paths, bool useWordForRtf) =>
        LoadAsync(paths.Select(path => new SourceRow(path, Refresh)).ToArray(), useWordForRtf, true);

    public Task<List<string>> ReloadRtfAsync(bool useWordForRtf) =>
        LoadAsync(Files.Where(row => Path.GetExtension(row.FilePath).Equals(".rtf", StringComparison.OrdinalIgnoreCase))
            .ToArray(), useWordForRtf, false);

    private async Task<List<string>> LoadAsync(SourceRow[] rows, bool useWordForRtf, bool append)
    {
        var errors = new List<string>();
        if (rows.Length == 0) return errors;
        IsImporting = true;
        CanSave = false;
        SavedPath = null;
        BatchProgress = 0;
        try
        {
            foreach (var row in rows)
            {
                row.Queue();
                if (append) Files.Add(row);
            }

            // Serialize Office automation and keep the original file order.
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                int number = i + 1;
                bool active = true;
                void SetStage(ImportStage stage)
                {
                    if (!active) return;
                    bool converting = stage == ImportStage.Converting;
                    row.Stage = converting ? Labels.ConvertingStage : Labels.ReadingStage;
                    string message = string.Format(converting ? Labels.Converting : Labels.Reading, row.Name);
                    Status = $"{number} / {rows.Length}   {message}";
                }

                SetStage(ImportStage.Reading);
                var progress = new Progress<ImportStage>(SetStage);
                try
                {
                    var source = await Task.Run(() => PdfSource.OpenAsync(row.FilePath, useWordForRtf, progress));
                    row.Complete(source);
                }
                catch (Exception ex)
                {
                    Files.Remove(row);
                    errors.Add($"{row.Name} — {ex.Message}");
                }
                active = false;
                BatchProgress = (double)number / rows.Length;
            }
        }
        finally
        {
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
        if (IsImporting) return;
        var invalid = Files.FirstOrDefault(row => row.Error != null);
        CanSave = HasFiles && invalid == null && Files.All(row => row.IsReady);
        Status = invalid != null
            ? $"«{invalid.Name}» — {invalid.Error}"
            : string.Format(Labels.Current.Summary, Files.Count, Files.Sum(row => row.Count));
    }
}

public sealed partial class SourceRow(string filePath, Action refresh) : ObservableObject
{
    public Labels Labels => Labels.Current;
    public string FilePath { get; } = filePath;
    public string Name => Path.GetFileName(FilePath);
    public PdfSource? Source { get; private set; }
    public int Count { get; private set; }
    public bool IsPending => !IsReady;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsPending))]
    public partial bool IsReady { get; private set; }
    [ObservableProperty] public partial string Stage { get; set; } = "";
    [ObservableProperty] public partial string Pages { get; private set; } = "";
    public bool HasError => Error != null;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; private set; }
    [ObservableProperty] public partial string Selection { get; set; } = "";

    public void Queue()
    {
        IsReady = false;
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
