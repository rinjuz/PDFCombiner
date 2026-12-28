using System.Globalization;
using System.Resources;

namespace PDFCombiner.Core;

public sealed class Labels
{
    private static readonly ResourceManager Resources = new("PDFCombiner.Core.Strings", typeof(Labels).Assembly);
    public static Labels Current { get; private set; } = new(CultureInfo.CurrentUICulture);

    private readonly CultureInfo culture;
    private Labels(CultureInfo culture) => this.culture = culture;

    public static void SetLanguage(string language) =>
        Current = new(language == "" ? CultureInfo.CurrentUICulture : CultureInfo.GetCultureInfo(language));

    private string Get(string key) => Resources.GetString(key, culture)!;

    public string Settings => Get(nameof(Settings));
    public string Language => Get(nameof(Language));
    public string Theme => Get(nameof(Theme));
    public string SystemDefault => Get(nameof(SystemDefault));
    public string Light => Get(nameof(Light));
    public string Dark => Get(nameof(Dark));
    public string Title => Get(nameof(Title));
    public string Clear => Get(nameof(Clear));
    public string Add => Get(nameof(Add));
    public string Hint => Get(nameof(Hint));
    public string File => Get(nameof(File));
    public string Files => Get(nameof(Files));
    public string Pages => Get(nameof(Pages));
    public string Range => Get(nameof(Range));
    public string Drag => Get(nameof(Drag));
    public string All => Get(nameof(All));
    public string Remove => Get(nameof(Remove));
    public string Drop => Get(nameof(Drop));
    public string Formats => Get(nameof(Formats));
    public string Open => Get(nameof(Open));
    public string Save => Get(nameof(Save));
    public string Reading => Get(nameof(Reading));
    public string Converting => Get(nameof(Converting));
    public string NotLoaded => Get(nameof(NotLoaded));
    public string Queued => Get(nameof(Queued));
    public string ReadingStage => Get(nameof(ReadingStage));
    public string ConvertingStage => Get(nameof(ConvertingStage));
    public string Conversions => Get(nameof(Conversions));
    public string ConversionHint => Get(nameof(ConversionHint));
    public string EnabledOptions => Get(nameof(EnabledOptions));
    public string Skip => Get(nameof(Skip));
    public string Stopping => Get(nameof(Stopping));
    public string Stop => Get(nameof(Stop));
    public string ImportError => Get(nameof(ImportError));
    public string Result => Get(nameof(Result));
    public string Document => Get(nameof(Document));
    public string Creating => Get(nameof(Creating));
    public string SaveError => Get(nameof(SaveError));
    public string OpenError => Get(nameof(OpenError));
    public string Viewer => Get(nameof(Viewer));
    public string Close => Get(nameof(Close));
    public string Saved => Get(nameof(Saved));
    public string Summary => Get(nameof(Summary));
    public string Empty => Get(nameof(Empty));
    public string WordRequired => Get(nameof(WordRequired));
    public string ExcelRequired => Get(nameof(ExcelRequired));
    public string PowerPointRequired => Get(nameof(PowerPointRequired));
    public string InvalidDocument => Get(nameof(InvalidDocument));
    public string Invalid => Get(nameof(Invalid));
    public string Duplicate => Get(nameof(Duplicate));
    public string Changed => Get(nameof(Changed));
    public string Overwrite => Get(nameof(Overwrite));
}
