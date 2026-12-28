using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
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

        private static readonly string PreferencesPath =
            File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag"))
                ? Path.Combine(AppContext.BaseDirectory, "settings.txt")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PDFCombiner", "settings.txt");

        private string language = "";
        private ElementTheme theme = ElementTheme.Default;
        internal ConversionOptions Conversions { get; private set; }

        private void LoadPreferences()
        {
            try
            {
                if (!File.Exists(PreferencesPath)) return;
                if (File.ReadAllLines(PreferencesPath) is [var code, var value, .. var options])
                {
                    if (Languages.Any(item => item.Code == code)) language = code;
                    if (Enum.TryParse<ElementTheme>(value, out var saved) && Enum.IsDefined(saved)) theme = saved;
                    if (options.Length > 0)
                    {
                        if (bool.TryParse(options[0], out bool useWord))
                            Conversions = useWord ? ConversionOptions.Default : ConversionOptions.RtfNet;
                        else
                        {
                            // Older settings may mix obsolete upgrade flags with current options.
                            foreach (string name in options[0].Split(',', StringSplitOptions.TrimEntries))
                                if (Enum.TryParse<ConversionOptions>(name, out var flag) && Enum.IsDefined(flag))
                                    Conversions |= flag;
                        }
                    }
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
            var conversions = new ComboBox
            {
                Header = labels.Conversions,
                Description = new TextBlock
                {
                    Text = labels.ConversionHint,
                    TextWrapping = TextWrapping.Wrap
                },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                IsTextSearchEnabled = false
            };
            var pending = Conversions;
            void AddOption(ConversionOptions flag, string text)
            {
                var check = new CheckBox
                {
                    Content = text, IsChecked = pending.HasFlag(flag),
                    IsHitTestVisible = false, IsTabStop = false
                };
                conversions.Items.Add(new ComboBoxItem { Content = check, Tag = flag });
            }
            if (PdfSource.WordAvailable) AddOption(ConversionOptions.RtfNet, "RTF → PDF (.NET)");
            AddOption(ConversionOptions.DocxNet, "DOC → DOCX → PDF (.NET)");
            AddOption(ConversionOptions.XlsxNet, "XLS → XLSX → PDF (.NET)");
            AddOption(ConversionOptions.PptxNet, "PPT → PPTX → PDF (.NET)");
            void UpdateSummary()
            {
                int count = conversions.Items.Cast<ComboBoxItem>().Count(item => pending.HasFlag((ConversionOptions)item.Tag));
                conversions.PlaceholderText = string.Format(labels.EnabledOptions, count);
            }
            UpdateSummary();
            conversions.SelectionChanged += (_, _) =>
            {
                if (conversions.SelectedItem is not ComboBoxItem { Tag: ConversionOptions flag, Content: CheckBox check }) return;
                pending ^= flag;
                check.IsChecked = pending.HasFlag(flag);
                conversions.SelectedIndex = -1;
                UpdateSummary();
            };
            var close = new Button
            {
                Content = new SymbolIcon(Symbol.Cancel),
                Style = (Style)Application.Current.Resources["SubtleButtonStyle"],
                HorizontalAlignment = HorizontalAlignment.Right
            };
            AutomationProperties.SetName(close, labels.Close);
            ToolTipService.SetToolTip(close, labels.Close);
            var heading = new TextBlock
            {
                Text = labels.Settings,
                Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"],
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(close, 1);
            var header = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = GridLength.Auto }
                },
                Children = { heading, close }
            };
            var dialog = new ContentDialog
            {
                XamlRoot = Root.XamlRoot,
                RequestedTheme = Root.ActualTheme,
                Content = new StackPanel { Spacing = 16, Children = { header, languages, themes, conversions } },
                PrimaryButtonText = "OK",
                DefaultButton = ContentDialogButton.Primary
            };
            AutomationProperties.SetName(dialog, labels.Settings);
            close.Click += (_, _) => dialog.Hide();
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

            language = languages.SelectedIndex > 0 ? Languages[languages.SelectedIndex - 1].Code : "";
            theme = (ElementTheme)themes.SelectedIndex;
            Conversions = pending;
            ApplyPreferences();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PreferencesPath)!);
                File.WriteAllLines(PreferencesPath, new[] { language, theme.ToString(), Conversions.ToString() });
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
