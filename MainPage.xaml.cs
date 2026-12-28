using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.Storage.Pickers;
using PDFCombiner.Core;
using PDFCombiner.ViewModels;

namespace PDFCombiner;

public sealed partial class MainPage : Page
{
    public MainPageViewModel ViewModel { get; } = new();

    public MainPage() => InitializeComponent();

    private async void AddFiles(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        var errors = new List<string>();
        try
        {
            var picker = new FileOpenPicker(App.Window.AppWindow.Id);
            foreach (string extension in new[] { ".pdf", ".jpg", ".jpeg", ".jfif", ".png", ".bmp", ".gif", ".tif", ".tiff" })
                picker.FileTypeFilter.Add(extension);

            var files = await picker.PickMultipleFilesAsync();
            if (files == null) return;
            foreach (var file in files)
            {
                string path = file.Path;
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
            ViewModel.Status = $"Сохранено в «{path}»";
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
