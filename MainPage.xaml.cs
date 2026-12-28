using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.Storage.Pickers;
using PDFCombiner.Core;
using PDFCombiner.ViewModels;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace PDFCombiner;

public sealed partial class MainPage : Page
{
    public MainPageViewModel ViewModel { get; } = new();

    public MainPage()
    {
        InitializeComponent();
        // ListView handles drag events itself when reordering is enabled.
        AddHandler(DragOverEvent, new DragEventHandler(OnFilesDragOver), true);
        AddHandler(DropEvent, new DragEventHandler(OnFilesDrop), true);
    }

    private MainWindow Window => (MainWindow)App.Window;

    private async void ShowSettings(object sender, RoutedEventArgs e)
    {
        bool previous = Window.UseWordForRtf;
        await Window.ShowSettingsAsync();
        if (previous != Window.UseWordForRtf)
            await ShowImportErrors(await ViewModel.ReloadRtfAsync(Window.UseWordForRtf));
    }

    private void OnFilesDragOver(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
        e.Handled = true;
        e.AcceptedOperation = IsEnabled && ViewModel.IsIdle ? DataPackageOperation.Copy : DataPackageOperation.None;
        if (IsEnabled && ViewModel.IsIdle) e.DragUIOverride.Caption = Labels.Current.Add;
    }

    private async void OnFilesDrop(object sender, DragEventArgs e)
    {
        if (!IsEnabled || ViewModel.IsImporting || !e.DataView.Contains(StandardDataFormats.StorageItems)) return;
        e.Handled = true;
        e.AcceptedOperation = DataPackageOperation.Copy;
        var deferral = e.GetDeferral();
        await ImportAsync(async () =>
        {
            try
            {
                var items = await e.DataView.GetStorageItemsAsync();
                return items.OfType<StorageFile>().Select(file => file.Path)
                    .Where(PdfSource.IsSupportedFile).ToArray();
            }
            finally
            {
                deferral.Complete();
            }
        });
    }

    private async void AddFiles(object sender, RoutedEventArgs e) =>
        await ImportAsync(async () =>
        {
            var picker = new FileOpenPicker(App.Window.AppWindow.Id);
            foreach (string extension in PdfSource.SupportedExtensions)
                picker.FileTypeFilter.Add(extension);
            var files = await picker.PickMultipleFilesAsync();
            return files is { Count: > 0 } ? files.Select(file => file.Path).ToArray() : null;
        });

    private async Task ImportAsync(Func<Task<string[]?>> getPaths)
    {
        IsEnabled = false;
        var errors = new List<string>();
        try
        {
            var paths = await getPaths();
            if (paths == null) return;
            IsEnabled = true;
            if (paths.Length == 0)
                errors.Add(Labels.Current.Drop + Environment.NewLine + Labels.Current.Formats);
            else
                errors = await ViewModel.ImportAsync(paths, Window.UseWordForRtf);
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }
        finally
        {
            IsEnabled = true;
        }
        await ShowImportErrors(errors);
    }

    private async Task ShowImportErrors(List<string> errors)
    {
        if (errors.Count > 0)
            await ShowError(Labels.Current.ImportError, string.Join(Environment.NewLine, errors));
    }

    private void ClearFiles(object sender, RoutedEventArgs e) => ViewModel.Files.Clear();

    private void Remove(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: SourceRow row })
            ViewModel.Files.Remove(row);
    }

    private async void Save(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        try
        {
            var picker = new FileSavePicker(App.Window.AppWindow.Id)
            {
                SuggestedFileName = Labels.Current.Result,
                DefaultFileExtension = ".pdf"
            };
            picker.FileTypeChoices.Add(Labels.Current.Document, new List<string> { ".pdf" });
            var file = await picker.PickSaveFileAsync();
            if (file == null) return;
            string path = file.Path;
            ViewModel.Status = Labels.Current.Creating;
            var sources = ViewModel.Files.Select(row => row.Source!).ToArray();
            await Task.Run(() => PdfSource.CombineAsync(sources, path));
            ViewModel.MarkSaved(path);
        }
        catch (Exception ex)
        {
            ViewModel.Refresh();
            await ShowError(Labels.Current.SaveError, ex.Message);
        }
        finally
        {
            IsEnabled = true;
        }
    }

    private async void OpenSavedPdf(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SavedPath is not string path) return;
        try
        {
            var file = await StorageFile.GetFileFromPathAsync(path);
            if (!await Windows.System.Launcher.LaunchFileAsync(file))
                await ShowError(Labels.Current.OpenError, Labels.Current.Viewer);
        }
        catch (Exception ex)
        {
            await ShowError(Labels.Current.OpenError, ex.Message);
        }
    }

    private async Task ShowError(string title, string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            RequestedTheme = ActualTheme,
            Title = title,
            Content = new ScrollViewer { Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap } },
            CloseButtonText = Labels.Current.Close
        };
        await dialog.ShowAsync();
    }
}
