using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PDFCombiner.Core;

public enum ImportStage { Reading, Converting }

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

    private readonly Type? officeType;

    private PdfSource(string path, int count, Type? officeType = null)
    {
        this.officeType = officeType;
        FilePath = path;
        PageCount = count > 0 ? count : throw new InvalidDataException(Labels.Current.Empty);
    }

    public static bool WordAvailable => Type.GetTypeFromProgID("Word.Application") != null;

    public static Task<PdfSource> OpenAsync(string path, bool useWordForRtf = true, IProgress<ImportStage>? progress = null)
    {
        bool builtInRtf = !useWordForRtf && Path.GetExtension(path).Equals(".rtf", StringComparison.OrdinalIgnoreCase);
        return OpenAsync(path, builtInRtf ? null : OfficeConverter.GetApplicationType(path), progress);
    }

    internal static async Task<PdfSource> OpenAsync(string path, Type? officeType, IProgress<ImportStage>? progress = null)
    {
        path = Path.GetFullPath(path);
        if (officeType == null && OfficeConverter.IsWorkbook(path))
            throw new InvalidOperationException(Labels.Current.ExcelRequired);
        if (officeType == null && OfficeConverter.IsPresentation(path))
            throw new InvalidOperationException(Labels.Current.PowerPointRequired);

        if (officeType != null) progress?.Report(ImportStage.Converting);
        using var export = officeType == null ? null : await OfficeConverter.ExportAsync(path, officeType);
        progress?.Report(ImportStage.Reading);
        if (export != null || Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            using var document = PdfReader.Open(export?.PdfPath ?? path, PdfDocumentOpenMode.Import);
            return new PdfSource(path, document.PageCount, officeType);
        }

        if (DocumentSource.Supports(path))
            return new PdfSource(path, DocumentSource.Read(path).PageCount);

        using var stream = File.OpenRead(path);
        using var image = await ImageSourceFile.OpenAsync(stream);
        return new PdfSource(path, image.PageCount);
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

    public static async Task CombineAsync(IReadOnlyList<PdfSource> sources, string destination)
    {
        destination = Path.GetFullPath(destination);
        if (sources.Any(s => string.Equals(s.FilePath, destination, StringComparison.OrdinalIgnoreCase)))
            throw new IOException(Labels.Current.Overwrite);

        using var output = new PdfDocument();
        foreach (var source in sources)
        {
            // Use the same renderer that determined the page numbers during import.
            if (source.officeType == null && DocumentSource.Supports(source.FilePath))
            {
                var document = DocumentSource.Read(source.FilePath);
                source.CheckPageCount(document.PageCount);
                foreach (int page in source.SelectedPages())
                    document.AppendPage(output, page);
                continue;
            }

            if (source.officeType == null && !source.IsPdf)
            {
                using var stream = File.OpenRead(source.FilePath);
                using var image = await ImageSourceFile.OpenAsync(stream);
                source.CheckPageCount(image.PageCount);
                foreach (int page in source.SelectedPages())
                    await image.AppendPageAsync(output, page);
                continue;
            }

            using var export = source.officeType == null ? null :
                await OfficeConverter.ExportAsync(source.FilePath, source.officeType);
            using var input = PdfReader.Open(export?.PdfPath ?? source.FilePath, PdfDocumentOpenMode.Import);
            source.CheckPageCount(input.PageCount);
            output.Version = Math.Max(output.Version, input.Version);
            foreach (int page in source.SelectedPages())
                output.AddPage(input.Pages[page - 1]);
        }

        // Replace the destination only after the entire PDF has been written.
        string temp = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
        var outputStream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite);
        try
        {
            using (outputStream)
                output.Save(outputStream);
            File.Move(temp, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
