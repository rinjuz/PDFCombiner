namespace PDFCombiner.Core;

[Flags]
public enum ConversionOptions
{
    Default = 0,
    RtfNet = 1,
    DocToDocx = 2,
    XlsToXlsx = 4,
    PptToPptx = 8,
    DocxNet = 16,
    XlsxNet = 32,
    PptxNet = 64
}

internal readonly record struct ConversionPlan(Type? Application, string? Intermediate, bool BuiltIn)
{
    public static ConversionPlan For(string path, ConversionOptions options)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        string? intermediate = extension switch
        {
            ".doc" when options.HasFlag(ConversionOptions.DocToDocx) => ".docx",
            ".xls" when options.HasFlag(ConversionOptions.XlsToXlsx) => ".xlsx",
            ".ppt" when options.HasFlag(ConversionOptions.PptToPptx) => ".pptx",
            _ => null
        };
        bool builtIn = (intermediate ?? extension) switch
        {
            ".rtf" => options.HasFlag(ConversionOptions.RtfNet),
            ".docx" => options.HasFlag(ConversionOptions.DocxNet),
            ".xlsx" => options.HasFlag(ConversionOptions.XlsxNet),
            ".pptx" => options.HasFlag(ConversionOptions.PptxNet),
            _ => false
        };
        var application = builtIn && intermediate == null ? null : OfficeConverter.GetApplicationType(path);
        return new(application, intermediate, builtIn || (application == null && extension is ".rtf" or ".docx"));
    }

    public Task<OfficeConverter?> PrepareAsync(string path, CancellationToken token,
        IProgress<ImportStage>? progress = null) =>
        Application == null ? Task.FromResult<OfficeConverter?>(null) :
            OfficeConverter.ExportAsync(path, Application, Intermediate, BuiltIn, token, progress);
}
