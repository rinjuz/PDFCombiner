using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace PDFCombiner.Core;

internal static class DocxReader
{
    private static XElement Load(ZipArchive zip, string name)
    {
        using var stream = zip.GetEntry(name)?.Open() ?? throw new InvalidDataException(Labels.Current.InvalidDocument);
        using var xml = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
        return XElement.Load(xml, LoadOptions.PreserveWhitespace);
    }

    public static void Read(string path, DocumentSource output)
    {
        using var zip = ZipFile.OpenRead(path);
        var root = Load(zip, "word/document.xml");
        XNamespace w = root.Name.Namespace;
        var body = root.Element(w + "body") ?? throw new InvalidDataException(Labels.Current.InvalidDocument);
        var section = body.Element(w + "sectPr");
        var size = section?.Element(w + "pgSz");
        var margins = section?.Element(w + "pgMar");
        double Points(XElement? element, string key, double fallback) =>
            int.TryParse((string?)element?.Attribute(w + key), out int n) ? n / 20d : fallback;
        output.SetPaper(Points(size, "w", 595), Points(size, "h", 842),
            Points(margins, "left", 54), Points(margins, "right", 54),
            Points(margins, "top", 54), Points(margins, "bottom", 54));

        XElement? relationships = null;
        foreach (var paragraph in body.Descendants(w + "p").Where(p => !p.Ancestors(w + "p").Any()))
        {
            var props = paragraph.Element(w + "pPr");
            if (Enabled(props, "pageBreakBefore")) output.PageBreak();
            output.Alignment = (string?)props?.Element(w + "jc")?.Attribute(w + "val");
            foreach (var run in paragraph.Descendants(w + "r").Where(r => r.Ancestors(w + "p").First() == paragraph))
            {
                var format = run.Element(w + "rPr");
                var style = new DocumentSource.Style(((int?)format?.Element(w + "sz")?.Attribute(w + "val") ?? 22) / 2d,
                    Enabled(format, "b"), Enabled(format, "i"));
                foreach (var item in run.Elements().Where(e => e.Name.Namespace == w))
                {
                    switch (item.Name.LocalName)
                    {
                        case "t": output.Text(item.Value, style); break;
                        case "tab": output.Text("\t", style); break;
                        case "br" when (string?)item.Attribute(w + "type") == "page": output.PageBreak(); break;
                        case "br": case "cr": output.BreakLine(); break;
                        case "drawing": DrawImage(item); break;
                    }
                }
            }
            var cell = paragraph.Parent;
            if (cell?.Name == w + "tc" && !paragraph.ElementsAfterSelf().Any() && cell.ElementsAfterSelf(w + "tc").Any())
                output.Text("\t", new DocumentSource.Style(11));
            else output.BreakLine();
        }

        bool Enabled(XElement? parent, string name) => parent?.Element(w + name) is { } element &&
            (string?)element.Attribute(w + "val") is not ("0" or "false" or "off");

        void DrawImage(XElement drawing)
        {
            var id = drawing.Descendants().FirstOrDefault(e => e.Name.LocalName == "blip")?
                .Attributes().FirstOrDefault(a => a.Name.LocalName == "embed")?.Value;
            if (id == null) return;
            relationships ??= Load(zip, "word/_rels/document.xml.rels");
            var link = relationships.Elements().FirstOrDefault(e => (string?)e.Attribute("Id") == id);
            if ((string?)link?.Attribute("TargetMode") == "External") return;
            if ((string?)link?.Attribute("Target") is not string target) return;
            string entry = target.StartsWith('/') ? target[1..] : "word/" + target;
            using var stream = zip.GetEntry(entry)?.Open() ?? throw new InvalidDataException(Labels.Current.InvalidDocument);
            using var data = new MemoryStream();
            stream.CopyTo(data);
            var extent = drawing.Descendants().FirstOrDefault(e => e.Name.LocalName == "extent");
            output.Image(data.ToArray(), ((long?)extent?.Attribute("cx") ?? 0) / 12700d,
                ((long?)extent?.Attribute("cy") ?? 0) / 12700d);
        }
    }
}
