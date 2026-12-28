using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PDFCombiner.Core;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace PDFCombiner
{
    /// <summary>
    /// The application window. This hosts a Frame that displays pages. Add your
    /// UI and logic to MainPage.xaml / MainPage.xaml.cs instead of here so you
    /// can use Page features such as navigation events and the Loaded lifecycle.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LoadPreferences();
            ApplyPreferences();

            if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
            {
                presenter.PreferredMinimumWidth = 690;
                presenter.PreferredMinimumHeight = 410;
            }

            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);

            AppWindow.SetIcon(System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Combiner", "AppIcon.ico"));

            // Navigate the root frame to the main page on startup.
            RootFrame.Navigate(typeof(MainPage));
        }

        private static readonly (string Code, string Name)[] Languages =
        [
            ("en", "English"), ("de", "Deutsch"), ("es", "Español"), ("fr", "Français"),
            ("it", "Italiano"), ("pt", "Português"), ("ru", "Русский"), ("uk", "Українська"),
            ("zh", "简体中文"), ("ja", "日本語"), ("ko", "한국어")
        ];

        private static readonly string PreferencesPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PDFCombiner", "settings.txt");

        private string language = "";
        private ElementTheme theme = ElementTheme.Default;
        internal bool UseWordForRtf { get; private set; } = true;

        private void LoadPreferences()
        {
            try
            {
                if (!File.Exists(PreferencesPath)) return;
                if (File.ReadAllLines(PreferencesPath) is [var code, var value, .. var options])
                {
                    if (Languages.Any(item => item.Code == code)) language = code;
                    if (Enum.TryParse<ElementTheme>(value, out var saved) && Enum.IsDefined(saved)) theme = saved;
                    if (options.Length > 0 && bool.TryParse(options[0], out bool useWord)) UseWordForRtf = useWord;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                System.Diagnostics.Debug.WriteLine(ex);
            }
        }

        private void ApplyPreferences()
        {
            Root.RequestedTheme = theme;
            Labels.SetLanguage(language);
            Root.Language = language == "" ? System.Globalization.CultureInfo.CurrentUICulture.Name : language;
            if (RootFrame.Content is MainPage page) page.ViewModel.UpdateLanguage();
        }

        internal async Task ShowSettingsAsync()
        {
            var labels = Labels.Current;
            var languages = new ComboBox
            {
                Header = labels.Language,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ItemsSource = Languages.Select(item => item.Name).Prepend(labels.SystemDefault).ToArray(),
                SelectedIndex = Array.FindIndex(Languages, item => item.Code == language) + 1
            };
            var themes = new ComboBox
            {
                Header = labels.Theme,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ItemsSource = new[] { labels.SystemDefault, labels.Light, labels.Dark },
                SelectedIndex = (int)theme
            };
            var rtf = new CheckBox
            {
                Content = new TextBlock { Text = labels.UseWordForRtf, TextWrapping = TextWrapping.Wrap },
                IsChecked = UseWordForRtf,
                Visibility = PdfSource.WordAvailable ? Visibility.Visible : Visibility.Collapsed
            };
            var dialog = new ContentDialog
            {
                XamlRoot = Root.XamlRoot,
                RequestedTheme = Root.ActualTheme,
                Title = labels.Settings,
                Content = new StackPanel { Spacing = 16, Children = { languages, themes, rtf } },
                PrimaryButtonText = labels.Apply,
                CloseButtonText = labels.Cancel,
                DefaultButton = ContentDialogButton.Primary
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

            language = languages.SelectedIndex > 0 ? Languages[languages.SelectedIndex - 1].Code : "";
            theme = (ElementTheme)themes.SelectedIndex;
            UseWordForRtf = rtf.IsChecked == true;
            ApplyPreferences();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PreferencesPath)!);
                File.WriteAllLines(PreferencesPath, new[] { language, theme.ToString(), UseWordForRtf.ToString() });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                await new ContentDialog
                {
                    XamlRoot = Root.XamlRoot, RequestedTheme = Root.ActualTheme,
                    Title = Labels.Current.Settings, Content = ex.Message, CloseButtonText = Labels.Current.Close
                }.ShowAsync();
            }
        }
    }
}
