using System.Xml.Linq;
using PdfSharp.Drawing;

namespace PDFCombiner.Core;

internal static class XlsxReader
{
    private const int Columns = 8, Rows = 39;
    private record Cell(int Column, string Value);

    public static void Read(string path, DocumentSource output)
    {
        using var parts = new OfficeParts(path);
        const string book = "xl/workbook.xml";
        var workbook = parts.Read(book);
        var links = parts.Links(book);
        var shared = parts.Contains("xl/sharedStrings.xml")
            ? parts.Read("xl/sharedStrings.xml").Elements().Select(Text).ToArray() : [];

        foreach (var sheet in workbook.Descendants(workbook.Name.Namespace + "sheet"))
        {
            output.Token.ThrowIfCancellationRequested();
            if ((string?)sheet.Attribute("state") is "hidden" or "veryHidden") continue;
            if (!links.TryGetValue(OfficeParts.Relationship(sheet), out var part)) continue;
            var xml = parts.Read(part);
            XNamespace ns = xml.Name.Namespace;
            var rows = new List<Cell[]>();
            foreach (var row in xml.Descendants(ns + "row"))
            {
                output.Token.ThrowIfCancellationRequested();
                if ((string?)row.Attribute("hidden") is "1" or "true") continue;
                var cells = new List<Cell>();
                int column = 0;
                foreach (var cell in row.Elements(ns + "c"))
                {
                    if ((string?)cell.Attribute("r") is string address)
                    {
                        column = 0;
                        foreach (char c in address.TakeWhile(char.IsAsciiLetter))
                            column = checked(column * 26 + char.ToUpperInvariant(c) - 'A' + 1);
                        column--;
                    }
                    string value = cell.Element(ns + "v")?.Value ?? "";
                    value = (string?)cell.Attribute("t") switch
                    {
                        "s" when int.TryParse(value, out int index) && (uint)index < shared.Length => shared[index],
                        "inlineStr" => Text(cell),
                        "b" => value == "1" ? "TRUE" : "FALSE",
                        _ when value == "" && cell.Element(ns + "f") is { } formula => "=" + formula.Value,
                        _ => value
                    };
                    if (value.Length > 0 && column >= 0) cells.Add(new(column, value));
                    column++;
                }
                if (cells.Count > 0) rows.Add(cells.ToArray());
            }
            string name = (string?)sheet.Attribute("name") ?? "";
            foreach (var chunk in rows.Chunk(Rows))
            {
                foreach (int block in chunk.SelectMany(r => r).Select(c => c.Column / Columns).Distinct().Order())
                {
                    int first = block * Columns;
                    var visible = chunk.Select(r => r.Where(c => c.Column / Columns == block).ToArray()).ToArray();
                    int count = visible.SelectMany(r => r).Max(c => c.Column) - first + 1;
                    output.AddPage(595, 842, g => Draw(g, name, visible, first, count));
                }
            }
        }
    }

    private static string Text(XElement item) =>
        string.Concat(item.Descendants(item.Name.Namespace + "t").Select(t => t.Value));

    private static void Draw(XGraphics g, string name, Cell[][] rows, int first, int count)
    {
        g.DrawString(name, new XFont("Arial", 13, XFontStyleEx.Bold), XBrushes.Black, 24, 30);
        double width = 547d / count;
        var font = new XFont("Arial", 10);
        for (int i = 0; i < rows.Length; i++)
        {
            double y = 44 + i * 19;
            for (int j = 0; j < count; j++)
                g.DrawRectangle(XPens.LightGray, 24 + j * width, y, width, 19);
            foreach (var cell in rows[i])
            {
                double x = 27 + (cell.Column - first) * width;
                string value = cell.Value.ReplaceLineEndings(" ");
                double length = g.MeasureString(value, font).Width;
                double size = length > width - 6 ? Math.Max(1, 10 * (width - 6) / length) : 10;
                var state = g.Save();
                g.IntersectClip(new XRect(x, y, width - 6, 19));
                g.DrawString(value, size == 10 ? font : new XFont("Arial", size), XBrushes.Black, x, y + 13);
                g.Restore(state);
            }
        }
    }
}
