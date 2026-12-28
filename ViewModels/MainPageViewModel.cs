using CommunityToolkit.Mvvm.ComponentModel;
using PDFCombiner.Core;
using System.Collections.ObjectModel;

namespace PDFCombiner.ViewModels;

public sealed partial class MainPageViewModel : ObservableObject
{
    public ObservableCollection<SourceRow> Files { get; } = [];

    [ObservableProperty] public partial string Status { get; set; } = "";
    [ObservableProperty] public partial bool CanSave { get; private set; }
    public bool CanOpen => SavedPath != null;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanOpen))]
    public partial string? SavedPath { get; private set; }

    public void MarkSaved(string path)
    {
        SavedPath = path;
        Status = $"Сохранено в «{path}»";
    }

    public bool IsEmpty => !HasFiles;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsEmpty))] public partial bool HasFiles { get; private set; }

    public MainPageViewModel()
    {
        Files.CollectionChanged += (_, _) => Refresh();
        Refresh();
    }

    public void Add(PdfSource source) => Files.Add(new SourceRow(source, Refresh));

    public void Refresh()
    {
        SavedPath = null;
        HasFiles = Files.Count > 0;
        var invalid = Files.FirstOrDefault(row => row.Error != null);
        CanSave = HasFiles && invalid == null;
        Status = invalid != null
            ? $"«{invalid.Source.Name}» — {invalid.Error}"
            : $"Файлов — {Files.Count}     Страниц в результате — {Files.Sum(row => row.Count)}";
    }
}

public sealed partial class SourceRow(PdfSource source, Action refresh) : ObservableObject
{
    public PdfSource Source { get; } = source;
    public int Count { get; private set; } = source.PageCount;
    public bool HasError => Error != null;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; private set; }
    [ObservableProperty] public partial string Selection { get; set; } = source.Selection;

    partial void OnSelectionChanged(string value)
    {
        Source.Selection = value;
        try
        {
            Count = Source.SelectedPages().Count();
            Error = null;
        }
        catch (FormatException ex)
        {
            Error = ex.Message;
        }
        refresh();
    }
}
