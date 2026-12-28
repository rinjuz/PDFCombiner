using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using NUnit.Framework;
using PDFCombiner.Core;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PdfCombinerUnitTests;

public class PdfSourceTests
{
    private string directory;
    private PdfSource first;
    private string destination;

    [SetUp]
    public async Task SetUp()
    {
        directory = Directory.CreateTempSubdirectory().FullName;
        destination = Path.Combine(directory, "result.pdf");
        first = await Create("first.pdf", 100, 200, 300, 400);
    }

    [TearDown]
    public void CleanUp() => Directory.Delete(directory, recursive: true);

    private async Task<PdfSource> Create(string name, params int[] widths)
    {
        string path = Path.Combine(directory, name);
        using var pdf = new PdfDocument();
        foreach (int width in widths)
            pdf.AddPage().Width = PdfSharp.Drawing.XUnit.FromPoint(width);
        pdf.Save(path);
        return await PdfSource.OpenAsync(path);
    }

    private void CheckWidths(params int[] expected)
    {
        using var result = PdfReader.Open(destination, PdfDocumentOpenMode.Import);
        Assert.That(Enumerable.Range(0, result.PageCount).Select(i => result.Pages[i].Width.Point),
            Is.EqualTo(expected));
    }

    [Test]
    public async Task CombinesInListOrderWithAllPagesByDefault()
    {
        var second = await Create("second.pdf", 500, 600);
        Assert.That(first.PageCount, Is.EqualTo(4));
        first.Selection = "4, 1–2";
        await PdfSource.CombineAsync([second, first], destination);
        CheckWidths(500, 600, 400, 100, 200);
    }

    [Test]
    public async Task ExtractsFromSingleFile()
    {
        first.Selection = "2-3";
        await PdfSource.CombineAsync([first], destination);
        CheckWidths(200, 300);
    }

    [TestCase("0")]
    [TestCase("3-2")]
    [TestCase("1,")]
    [TestCase("1-5")]
    [TestCase("1-2,2")]
    [TestCase("a")]
    public void InvalidSelectionLeavesExistingFileIntact(string selection)
    {
        File.WriteAllText(destination, "original");
        first.Selection = selection;
        Assert.ThrowsAsync<FormatException>(() => PdfSource.CombineAsync([first], destination));
        Assert.That(File.ReadAllText(destination), Is.EqualTo("original"));
    }

    [Test]
    public void FiltersMixedDropWithoutChangingFileOrder()
    {
        string[] paths = ["scan.TiF", "notes.txt", "a.PDF", "b.jfif", "c.png.exe", "d.JPEG", "e.PNG", "no-extension"];
        Assert.That(paths.Where(PdfSource.IsSupportedFile),
            Is.EqualTo(new[] { "scan.TiF", "a.PDF", "b.jfif", "d.JPEG", "e.PNG" }));
    }

    [Test]
    public async Task ChangedPageCountLeavesDestinationIntact()
    {
        await Create("first.pdf", 120);
        File.WriteAllText(destination, "original");
        Assert.ThrowsAsync<InvalidDataException>(() => PdfSource.CombineAsync([first], destination));
        Assert.That(File.ReadAllText(destination), Is.EqualTo("original"));
    }

    [Test]
    public async Task ReplacesExistingOutputWithSelectedPages()
    {
        await PdfSource.CombineAsync([first], destination);
        first.Selection = "4; 1—2";
        await PdfSource.CombineAsync([first], destination);
        CheckWidths(400, 100, 200);
    }

    [Test]
    public void CannotOverwriteInput()
    {
        Assert.ThrowsAsync<IOException>(() => PdfSource.CombineAsync([first], first.FilePath));
    }

    private async Task<PdfSource> CreateImage(string name, Guid codec, params int[] widths)
    {
        string path = Path.Combine(directory, name);
        using (var stream = File.Create(path))
        using (var output = stream.AsRandomAccessStream())
        {
            var encoder = await BitmapEncoder.CreateAsync(codec, output);
            for (int i = 0; i < widths.Length; i++)
            {
                if (i > 0) await encoder.GoToNextFrameAsync();
                encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore,
                    (uint)widths[i], 64, 96, 96, new byte[widths[i] * 64 * 4]);
            }
            await encoder.FlushAsync();
        }
        return await PdfSource.OpenAsync(path);
    }

    [TestCase("PNG")]
    [TestCase("jpg")]
    [TestCase("bmp")]
    [TestCase("gif")]
    public async Task MixesImageAndSelectedPdfPages(string extension)
    {
        var image = await CreateImage("image." + extension, extension switch
        {
            "PNG" => BitmapEncoder.PngEncoderId,
            "jpg" => BitmapEncoder.JpegEncoderId,
            "bmp" => BitmapEncoder.BmpEncoderId,
            "gif" => BitmapEncoder.GifEncoderId,
            _ => throw new ArgumentException(extension)
        }, 128);
        Assert.That(image.PageCount, Is.EqualTo(1));
        first.Selection = "2";
        await PdfSource.CombineAsync([image, first], destination);
        using var pdf = PdfReader.Open(destination, PdfDocumentOpenMode.Import);
        Assert.That(pdf.PageCount, Is.EqualTo(2));
        Assert.That(pdf.Pages[0].Width.Point / pdf.Pages[0].Height.Point, Is.EqualTo(2).Within(0.001));
        Assert.That(pdf.Pages[0].Contents.Elements.Count, Is.Positive);
        Assert.That(pdf.Pages[1].Width.Point, Is.EqualTo(200));
    }

    [Test]
    public async Task ExtractsSelectedTiffFramesInRequestedOrder()
    {
        var image = await CreateImage("scan.tif", BitmapEncoder.TiffEncoderId, 128, 256, 384);
        Assert.That(image.PageCount, Is.EqualTo(3));
        image.Selection = "3,1";
        await PdfSource.CombineAsync([image], destination);
        CheckWidths(288, 96);
    }
}
