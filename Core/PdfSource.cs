using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PDFCombiner.Core;

public readonly record struct ImportStage(string? TargetFormat)
{
    public static ImportStage Reading => default;
    public static ImportStage Converting => new("PDF");
}

public readonly record struct SourceProgress(int Number, int Total, string Name);

public sealed class PdfSource
{
    public static IReadOnlyList<string> SupportedExtensions { get; } =
        [".pdf", ".docx", ".doc", ".rtf", ".xls", ".xlsx", ".ppt", ".pptx",
         ".jpg", ".jpeg", ".jfif", ".png", ".bmp", ".gif", ".tif", ".tiff"];

    public static bool IsSupportedFile(string path) =>
        SupportedExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    public string FilePath { get; }
    public string Name => Path.GetFileName(FilePath);
    public int PageCount { get; }
    public string Selection { get; set; } = "";
    private bool IsPdf => Path.GetExtension(FilePath).Equals(".pdf", StringComparison.OrdinalIgnoreCase);

    private readonly ConversionPlan plan;

    private PdfSource(string path, int count, ConversionPlan plan)
    {
        this.plan = plan;
        FilePath = path;
        PageCount = count > 0 ? count : throw new InvalidDataException(Labels.Current.Empty);
    }

    public static bool WordAvailable => Type.GetTypeFromProgID("Word.Application") != null;

    public static bool LoadMethodChanged(string path, ConversionOptions previous, ConversionOptions next) =>
        ConversionPlan.For(path, previous) != ConversionPlan.For(path, next);

    public static Task<PdfSource> OpenAsync(string path, bool useWordForRtf = true, IProgress<ImportStage>? progress = null) =>
        OpenAsync(path, useWordForRtf ? ConversionOptions.Default : ConversionOptions.RtfNet, progress);

    public static Task<PdfSource> OpenAsync(string path, ConversionOptions options,
        IProgress<ImportStage>? progress = null, CancellationToken token = default) =>
        OpenAsync(path, ConversionPlan.For(path, options), progress, token);

    internal static Task<PdfSource> OpenAsync(string path, Type? officeType) =>
        OpenAsync(path, new ConversionPlan(officeType, null, officeType == null && DocumentSource.Supports(path)), null, default);

    private static async Task<PdfSource> OpenAsync(string path, ConversionPlan plan,
        IProgress<ImportStage>? progress, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        path = Path.GetFullPath(path);
        if (plan.Application == null && (!plan.BuiltIn || plan.Intermediate != null))
        {
            if (OfficeConverter.IsWorkbook(path)) throw new InvalidOperationException(Labels.Current.ExcelRequired);
            if (OfficeConverter.IsPresentation(path)) throw new InvalidOperationException(Labels.Current.PowerPointRequired);
            if (DocumentSource.Supports(path)) throw new InvalidOperationException(Labels.Current.WordRequired);
        }

        using var export = await plan.PrepareAsync(path, token, progress);
        token.ThrowIfCancellationRequested();
        progress?.Report(ImportStage.Reading);
        string input = export?.OutputPath ?? path;
        if (plan.BuiltIn)
            return new PdfSource(path, DocumentSource.Read(input, token).PageCount, plan);
        if (export != null || Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            using var document = PdfReader.Open(input, PdfDocumentOpenMode.Import);
            return new PdfSource(path, document.PageCount, plan);
        }

        using var stream = File.OpenRead(path);
        using var image = await ImageSourceFile.OpenAsync(stream);
        return new PdfSource(path, image.PageCount, plan);
    }

    internal static IEnumerable<int> ParsePages(string selection, int count)
    {
        if (string.IsNullOrWhiteSpace(selection))
            return Enumerable.Range(1, count);

        var pages = new List<int>();
        var seen = new HashSet<int>();
        foreach (var part in selection.Replace('–', '-').Replace('—', '-').Split(',', ';'))
        {
            var bounds = part.Split('-');
            if (bounds.Length > 2 || !int.TryParse(bounds[0], out int start) ||
                !int.TryParse(bounds[^1], out int end) || start < 1 || end < start || end > count)
                throw new FormatException(string.Format(Labels.Current.Invalid, count));

            for (int page = start; page <= end; page++)
            {
                if (!seen.Add(page))
                    throw new FormatException(string.Format(Labels.Current.Duplicate, page));
                pages.Add(page);
            }
        }
        return pages;
    }

    public IEnumerable<int> SelectedPages() => ParsePages(Selection, PageCount);

    private void CheckPageCount(int count)
    {
        if (count != PageCount)
            throw new InvalidDataException(string.Format(Labels.Current.Changed, Name));
    }

    // Report the percentage of selected pages added, or null during unmeasurable work.
    public static async Task CombineAsync(IReadOnlyList<PdfSource> sources, string destination,
        IProgress<int?>? progress = null, CancellationToken token = default,
        IProgress<SourceProgress?>? fileProgress = null)
    {
        token.ThrowIfCancellationRequested();
        destination = Path.GetFullPath(destination);
        if (sources.Any(s => string.Equals(s.FilePath, destination, StringComparison.OrdinalIgnoreCase)))
            throw new IOException(Labels.Current.Overwrite);

        var selections = sources.Select(source => (source, pages: source.SelectedPages())).ToArray();
        int total = selections.Sum(item => item.pages.Count());
        using var output = new PdfDocument();
        int? lastPercent = null;
        void PageAdded()
        {
            int percent = (int)(100L * output.PageCount / total);
            if (percent == lastPercent) return;
            lastPercent = percent;
            progress?.Report(percent);
        }

        for (int i = 0; i < selections.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var (source, pages) = selections[i];
            fileProgress?.Report(new SourceProgress(i + 1, selections.Length, source.Name));
            if (source.plan.Application != null)
            {
                lastPercent = null;
                progress?.Report(null);
            }
            // Use the same renderer that determined the page numbers during import.
            using var export = await source.plan.PrepareAsync(source.FilePath, token);
            token.ThrowIfCancellationRequested();
            string path = export?.OutputPath ?? source.FilePath;
            if (source.plan.BuiltIn)
            {
                var document = DocumentSource.Read(path, token);
                source.CheckPageCount(document.PageCount);
                foreach (int page in pages)
                {
                    token.ThrowIfCancellationRequested();
                    document.AppendPage(output, page);
                    PageAdded();
                }
                continue;
            }

            if (export == null && !source.IsPdf)
            {
                using var stream = File.OpenRead(source.FilePath);
                using var image = await ImageSourceFile.OpenAsync(stream);
                source.CheckPageCount(image.PageCount);
                foreach (int page in pages)
                {
                    token.ThrowIfCancellationRequested();
                    await image.AppendPageAsync(output, page);
                    PageAdded();
                }
                continue;
            }

            using var input = PdfReader.Open(path, PdfDocumentOpenMode.Import);
            source.CheckPageCount(input.PageCount);
            output.Version = Math.Max(output.Version, input.Version);
            foreach (int page in pages)
            {
                token.ThrowIfCancellationRequested();
                output.AddPage(input.Pages[page - 1]);
                PageAdded();
            }
        }

        token.ThrowIfCancellationRequested();
        fileProgress?.Report(null);
        progress?.Report(null);
        token.ThrowIfCancellationRequested();
        // Replace the destination only after the entire PDF has been written.
        string temp = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
        var outputStream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite);
        try
        {
            using (outputStream)
                output.Save(outputStream);
            token.ThrowIfCancellationRequested();
            File.Move(temp, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
