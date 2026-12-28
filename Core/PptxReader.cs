using System.Xml.Linq;
using PdfSharp.Drawing;

namespace PDFCombiner.Core;

internal static class PptxReader
{
    private static double Points(XElement? element, string key, double fallback = 0) =>
        (long?)element?.Attribute(key) is long n ? n / 12700d : fallback;

    public static void Read(string path, DocumentSource output)
    {
        using var parts = new OfficeParts(path);
        const string main = "ppt/presentation.xml";
        var root = parts.Read(main);
        var links = parts.Links(main);
        XNamespace p = root.Name.Namespace;
        var size = root.Element(p + "sldSz");
        double width = Points(size, "cx", 720), height = Points(size, "cy", 540);
        if (width is <= 0 or > 14400 || height is <= 0 or > 14400)
            throw new InvalidDataException(Labels.Current.InvalidDocument);

        foreach (var id in root.Descendants(p + "sldId"))
        {
            output.Token.ThrowIfCancellationRequested();
            if (!links.TryGetValue(OfficeParts.Relationship(id), out string? part))
                throw new InvalidDataException(Labels.Current.InvalidDocument);
            var slide = parts.Read(part);
            if ((string?)slide.Attribute("show") is "0" or "false") continue;
            var media = parts.Links(part);
            var draws = new List<Action<XGraphics>>();
            double cursor = 24;
            foreach (var shape in slide.Descendants().Where(e => e.Name == p + "sp" || e.Name == p + "pic" || e.Name == p + "graphicFrame"))
            {
                var transform = shape.Descendants().FirstOrDefault(e => e.Name.LocalName == "xfrm");
                var offset = transform?.Elements().FirstOrDefault(e => e.Name.LocalName == "off");
                var extent = transform?.Elements().FirstOrDefault(e => e.Name.LocalName == "ext");
                double x = Points(offset, "x", 24), y = Points(offset, "y", cursor);
                double w = Points(extent, "cx", width - 48), h = Points(extent, "cy", height - y - 16);
                if (w <= 0 || h <= 0) continue;
                if (shape.Name == p + "pic")
                {
                    var embed = shape.Descendants().Attributes().FirstOrDefault(a => a.Name.LocalName == "embed");
                    if (embed == null || !media.TryGetValue(embed.Value, out string? image)) continue;
                    if (Path.GetExtension(image).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg")) continue;
                    var bytes = parts.Bytes(image);
                    draws.Add(g =>
                    {
                        using var picture = XImage.FromStream(new MemoryStream(bytes));
                        g.DrawImage(picture, x, y, w, h);
                    });
                    continue;
                }
                var paragraphs = shape.Descendants().Where(e => e.Name.LocalName == "p")
                    .Select(e => string.Concat(e.Descendants().Where(t => t.Name.LocalName == "t").Select(t => t.Value)))
                    .Where(s => s.Length > 0).ToArray();
                if (paragraphs.Length == 0) continue;
                double fontSize = (int?)shape.Descendants().FirstOrDefault(e => e.Name.LocalName == "rPr")?.Attribute("sz") / 100d ?? 18;
                fontSize = Math.Clamp(Math.Min(fontSize, h / paragraphs.Length / 1.2), 1, 200);
                cursor = y + fontSize * paragraphs.Length * 1.2 + 10;
                draws.Add(g =>
                {
                    var font = new XFont("Arial", fontSize);
                    for (int i = 0; i < paragraphs.Length; i++)
                    {
                        string text = paragraphs[i];
                        double length = g.MeasureString(text, font).Width;
                        var fit = length > w ? new XFont("Arial", Math.Max(1, fontSize * w / length)) : font;
                        g.DrawString(text, fit, XBrushes.Black, x, y + fontSize * (1 + 1.2 * i));
                    }
                });
            }
            output.AddPage(width, height, g => { foreach (var draw in draws) draw(g); });
        }
    }
}
