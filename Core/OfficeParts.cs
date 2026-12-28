using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace PDFCombiner.Core;

internal sealed class OfficeParts(string path) : IDisposable
{
    private readonly ZipArchive zip = ZipFile.OpenRead(path);

    public void Dispose() => zip.Dispose();
    public bool Contains(string part) => zip.GetEntry(part) != null;

    public XElement Read(string part)
    {
        using var stream = zip.GetEntry(part)?.Open() ?? throw new InvalidDataException(Labels.Current.InvalidDocument);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
        return XElement.Load(reader, LoadOptions.PreserveWhitespace);
    }

    public byte[] Bytes(string part)
    {
        using var stream = zip.GetEntry(part)?.Open() ?? throw new InvalidDataException(Labels.Current.InvalidDocument);
        using var data = new MemoryStream();
        stream.CopyTo(data);
        return data.ToArray();
    }

    public Dictionary<string, string> Links(string part)
    {
        int slash = part.LastIndexOf('/') + 1;
        string rels = part[..slash] + "_rels/" + part[slash..] + ".rels";
        var links = new Dictionary<string, string>();
        if (!Contains(rels)) return links;
        var origin = new Uri("https://package.invalid/" + part);
        foreach (var link in Read(rels).Elements())
        {
            if ((string?)link.Attribute("TargetMode") == "External") continue;
            if ((string?)link.Attribute("Id") is string id && (string?)link.Attribute("Target") is string target &&
                Uri.TryCreate(origin, target, out var uri) && uri.Host == origin.Host)
                links[id] = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
        }
        return links;
    }

    public static string Relationship(XElement element) =>
        element.Attributes().FirstOrDefault(a => a.Name.LocalName == "id" && a.Name.Namespace != XNamespace.None)?.Value
            ?? throw new InvalidDataException(Labels.Current.InvalidDocument);
}
