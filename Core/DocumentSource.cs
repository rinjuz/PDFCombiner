using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace PDFCombiner.Core;

// Keep layout independent of the output order, including for non-contiguous selections.
internal sealed class DocumentSource
{
    internal readonly record struct Style(double Size = 11, bool Bold = false, bool Italic = false);
    private readonly Dictionary<Style, XFont> fonts = [];
    private readonly List<List<Action<XGraphics>>> pages = [[]];
    private readonly List<(string Text, XFont Font, double Width)> line = [];
    private bool afterImage;
    private double width = 595, height = 842, left = 54, right = 54, top = 54, bottom = 54;
    private double y = 54, lineWidth, lineHeight;
    private double Available => width - left - right;
    private readonly List<(double Width, double Height, Action<XGraphics> Draw)> fixedPages = [];
    public int PageCount => fixedPages.Count > 0 ? fixedPages.Count : pages.Count;
    internal CancellationToken Token { get; private init; }

    internal void AddPage(double width, double height, Action<XGraphics> draw) =>
        fixedPages.Add((width, height, draw));
    public string? Alignment { get; set; }

    static DocumentSource() => GlobalFontSettings.UseWindowsFontsUnderWindows = true;

    public static bool Supports(string path) => Path.GetExtension(path).ToLowerInvariant() is ".docx" or ".doc" or ".rtf";

    public static DocumentSource Read(string path, CancellationToken token = default)
    {
        var result = new DocumentSource { Token = token };
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".doc":
                throw new InvalidOperationException(Labels.Current.WordRequired);
            case ".docx":
                DocxReader.Read(path, result);
                break;
            case ".rtf":
                RtfReader.Read(path, result);
                break;
            case ".xlsx":
                XlsxReader.Read(path, result);
                break;
            case ".pptx":
                PptxReader.Read(path, result);
                break;
        }
        result.Flush();
        if (result.fixedPages.Count == 0 && result.pages.All(p => p.Count == 0))
            throw new InvalidDataException(Labels.Current.Empty);
        return result;
    }

    public void SetPaper(double w, double h, double l, double r, double t, double b)
    {
        if (w is <= 0 or > 14400 || h is <= 0 or > 14400 || l < 0 || r < 0 || t < 0 || b < 0 ||
            w - l - r < 24 || h - t - b < 24) return;
        (width, height, left, right, top, bottom, y) = (w, h, l, r, t, b, t);
    }

    public void AppendPage(PdfDocument output, int number)
    {
        var page = output.AddPage();
        if (fixedPages.Count > 0)
        {
            var item = fixedPages[number - 1];
            page.Width = XUnit.FromPoint(item.Width);
            page.Height = XUnit.FromPoint(item.Height);
            using var canvas = XGraphics.FromPdfPage(page);
            item.Draw(canvas);
            return;
        }
        page.Width = XUnit.FromPoint(width);
        page.Height = XUnit.FromPoint(height);
        using var graphics = XGraphics.FromPdfPage(page);
        foreach (var draw in pages[number - 1]) draw(graphics);
    }

    public void PageBreak()
    {
        Flush();
        afterImage = false;
        pages.Add([]);
        y = top;
    }

    private void EnsureSpace(double size)
    {
        if (y > top && y + size > height - bottom)
        {
            pages.Add([]);
            y = top;
        }
    }

    public void BreakLine(double minimum = 13)
    {
        if (afterImage)
        {
            afterImage = false;
            return;
        }
        lineHeight = Math.Max(lineHeight, minimum);
        Flush();
    }

    private void Flush()
    {
        if (lineHeight == 0) return;
        EnsureSpace(lineHeight);
        double x = left + (Alignment switch
        {
            "center" => (Available - lineWidth) / 2,
            "right" or "end" => Available - lineWidth,
            _ => 0
        });
        double baseline = y + lineHeight * .8;
        // Emit each continuous run as one PDF string so text remains searchable.
        var run = new System.Text.StringBuilder();
        XFont? current = null;
        double start = x;
        foreach (var (text, font, size) in line)
        {
            if (current != font)
            {
                if (current != null) DrawRun(current, start, run.ToString());
                run.Clear();
                current = font;
                start = x;
            }
            run.Append(text);
            x += size;
        }
        if (current != null) DrawRun(current, start, run.ToString());
        y += lineHeight;
        line.Clear();
        lineWidth = lineHeight = 0;

        void DrawRun(XFont font, double position, string value) =>
            pages[^1].Add(g => g.DrawString(value, font, XBrushes.Black, position, baseline));
    }

    public void Image(byte[] data, double w, double h)
    {
        Flush();
        using var image = XImage.FromStream(new MemoryStream(data));
        if (w <= 0 || h <= 0) (w, h) = (image.PointWidth, image.PointHeight);
        double scale = Math.Min(1, Math.Min(Available / w, (height - top - bottom) / h));
        w *= scale;
        h *= scale;
        EnsureSpace(h);
        double start = y;
        pages[^1].Add(g =>
        {
            using var picture = XImage.FromStream(new MemoryStream(data));
            g.DrawImage(picture, left, start, w, h);
        });
        y += h;
        afterImage = true;
    }

    public void Text(string value, Style style)
    {
        if (value.Length == 0) return;
        afterImage = false;
        if (!fonts.TryGetValue(style, out var font))
        {
            var flags = (style.Bold ? XFontStyleEx.Bold : 0) | (style.Italic ? XFontStyleEx.Italic : 0);
            fonts[style] = font = new XFont("Arial", Math.Clamp(style.Size, 1, 200), flags);
        }

        using var measure = XGraphics.CreateMeasureContext(new XSize(width, height), XGraphicsUnit.Point, XPageDirection.Downwards);
        value = value.Replace("\t", "    ");
        for (int i = 0; i < value.Length;)
        {
            Token.ThrowIfCancellationRequested();
            int start = i++;
            while (i < value.Length && char.IsWhiteSpace(value[i]) == char.IsWhiteSpace(value[start]) && i - start < 256)
                i++;
            if (i < value.Length && char.IsHighSurrogate(value[i - 1])) i++;
            string part = value[start..i];
            double size = measure.MeasureString(part, font).Width;
            if (lineWidth + size > Available)
            {
                Flush();
                if (char.IsWhiteSpace(part[0])) continue;
            }
            if (size > Available && part.Length > 1)
            {
                foreach (var rune in part.EnumerateRunes())
                {
                    string symbol = rune.ToString();
                    double advance = measure.MeasureString(symbol, font).Width;
                    if (lineWidth + advance > Available) Flush();
                    Add(symbol, advance);
                }
            }
            else Add(part, size);
        }

        void Add(string text, double size)
        {
            line.Add((text, font, size));
            lineWidth += size;
            lineHeight = Math.Max(lineHeight, font.Size * 1.25);
        }
    }
}
