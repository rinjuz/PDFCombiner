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

    private void OnFilesDragOver(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
        e.Handled = true;
        e.AcceptedOperation = IsEnabled ? DataPackageOperation.Copy : DataPackageOperation.None;
        if (IsEnabled) e.DragUIOverride.Caption = "Добавить файлы";
    }

    private async void OnFilesDrop(object sender, DragEventArgs e)
    {
        if (!IsEnabled || !e.DataView.Contains(StandardDataFormats.StorageItems)) return;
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
            if (paths.Length == 0)
                errors.Add("Выберите PDF или изображения JPEG, PNG, BMP, GIF или TIFF.");
            foreach (string path in paths)
            {
                ViewModel.Status = $"Чтение файла «{Path.GetFileName(path)}»…";
                try
                {
                    ViewModel.Add(await Task.Run(() => PdfSource.OpenAsync(path)));
                }
                catch (Exception ex)
                {
                    errors.Add($"{Path.GetFileName(path)} — {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }
        finally
        {
            IsEnabled = true;
            ViewModel.Refresh();
        }
        if (errors.Count > 0)
            await ShowError("Не удалось открыть файлы", string.Join(Environment.NewLine, errors));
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
                SuggestedFileName = "Результат",
                DefaultFileExtension = ".pdf"
            };
            picker.FileTypeChoices.Add("Документ PDF", new List<string> { ".pdf" });
            var file = await picker.PickSaveFileAsync();
            if (file == null) return;
            string path = file.Path;
            ViewModel.Status = "Создание PDF…";
            var sources = ViewModel.Files.Select(row => row.Source).ToArray();
            await Task.Run(() => PdfSource.CombineAsync(sources, path));
            ViewModel.MarkSaved(path);
        }
        catch (Exception ex)
        {
            ViewModel.Refresh();
            await ShowError("Не удалось создать PDF", ex.Message);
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
                await ShowError("Не удалось открыть PDF", "Выберите приложение для просмотра PDF в настройках Windows.");
        }
        catch (Exception ex)
        {
            await ShowError("Не удалось открыть PDF", ex.Message);
        }
    }

    private async Task ShowError(string title, string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = title,
            Content = new ScrollViewer { Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap } },
            CloseButtonText = "Закрыть"
        };
        await dialog.ShowAsync();
    }
}
