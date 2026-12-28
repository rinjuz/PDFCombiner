using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using NUnit.Framework;
using PDFCombiner.Core;
using PdfSharp.Pdf.IO;

namespace PdfCombinerUnitTests;

public class DocumentTests
{
    private string directory;
    private string destination;

    [SetUp]
    public void SetUp()
    {
        directory = Directory.CreateTempSubdirectory().FullName;
        destination = Path.Combine(directory, "result.pdf");
    }

    [TearDown]
    public void CleanUp() => Directory.Delete(directory, recursive: true);

    private async Task CheckAlternativeConversion(string path, ConversionOptions upgrade, ConversionOptions builtIn)
    {
        bool legacy = Path.GetExtension(path).Length == 4;
        var intermediate = new ImportStage(Path.GetExtension(path)[1..].ToUpperInvariant() + "X");
        if (legacy)
        {
            var officeStages = new ImportStages();
            var modern = await PdfSource.OpenAsync(path, upgrade, officeStages);
            Assert.That(officeStages, Is.EqualTo(new[] { intermediate, ImportStage.Converting, ImportStage.Reading }));
            Assert.That(modern.PageCount, Is.EqualTo(2));
        }
        var stages = new ImportStages();
        var source = await PdfSource.OpenAsync(path, upgrade | builtIn, stages);
        Assert.That(stages, Is.EqualTo(legacy
            ? new[] { intermediate, ImportStage.Reading }
            : new[] { ImportStage.Reading }));
        Assert.That(source.PageCount, Is.EqualTo(2));
        source.Selection = "2";
        string output = Path.Combine(directory, "managed.pdf");
        await PdfSource.CombineAsync([source], output);
        using var pdf = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        Assert.That(pdf.PageCount, Is.EqualTo(1));
        Assert.That(pdf.Pages[0].Resources.Elements.ContainsKey("/Font"), Is.True);
    }

    [TestCase("a.DOC")]
    [TestCase("a.docX")]
    [TestCase("a.RTF")]
    [TestCase("a.XLS")]
    [TestCase("a.XlsX")]
    [TestCase("a.PPT")]
    [TestCase("a.PptX")]
    public void AcceptsDocuments(string path) => Assert.That(PdfSource.IsSupportedFile(path));

    [TestCase("a.ppt")]
    [TestCase("a.PPTX")]
    public void MissingPowerPointExplainsWhyPresentationCannotBeConverted(string path)
    {
        var error = Assert.ThrowsAsync<InvalidOperationException>(() => PdfSource.OpenAsync(path, null));
        Assert.That(error.Message, Does.Contain("Microsoft PowerPoint"));
    }

    [TestCase("ppt", 1)]
    [TestCase("pptx", 24)]
    [Explicit("Requires desktop Microsoft PowerPoint"), Apartment(System.Threading.ApartmentState.STA)]
    public async Task ImportsPowerPointLayout(string extension, int format)
    {
        string path = Path.Combine(directory, "layout." + extension);
        dynamic app = Activator.CreateInstance(Type.GetTypeFromProgID("PowerPoint.Application", true));
        dynamic deck = app.Presentations.Add(0);
        try
        {
            deck.PageSetup.SlideWidth = 800f;
            deck.PageSetup.SlideHeight = 450f;
            deck.Slides.Add(1, 12); // ppLayoutBlank
            dynamic slide = deck.Slides.Add(2, 12);
            slide.Shapes.AddTextbox(1, 50f, 50f, 400f, 80f).TextFrame.TextRange.Text = "Второй слайд";
            deck.SaveAs(path, format);
        }
        finally { deck.Close(); }

        byte[] original = File.ReadAllBytes(path);
        int count = app.Presentations.Count;
        int security = app.AutomationSecurity;
        var stages = new ImportStages();
        var source = await PdfSource.OpenAsync(path, progress: stages);
        Assert.That(stages, Is.EqualTo(new[] { ImportStage.Converting, ImportStage.Reading }));
        Assert.That(source.PageCount, Is.EqualTo(2));
        source.Selection = "2";
        await PdfSource.CombineAsync([source], destination);
        using var pdf = PdfReader.Open(destination, PdfDocumentOpenMode.Import);
        Assert.That(pdf.PageCount, Is.EqualTo(1));
        Assert.That(pdf.Pages[0].Width.Point, Is.EqualTo(800).Within(0.1));
        Assert.That(pdf.Pages[0].Height.Point, Is.EqualTo(450).Within(0.1));
        Assert.That(pdf.Pages[0].Resources.Elements.ContainsKey("/Font"), Is.True);
        await CheckAlternativeConversion(path, ConversionOptions.PptToPptx, ConversionOptions.PptxNet);
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(original));
        Assert.That((int)app.Presentations.Count, Is.EqualTo(count));
        Assert.That((int)app.AutomationSecurity, Is.EqualTo(security));
    }

    [TestCase("a.xls")]
    [TestCase("a.XLSX")]
    public void MissingExcelExplainsWhyWorkbookCannotBeConverted(string path)
    {
        var error = Assert.ThrowsAsync<InvalidOperationException>(() => PdfSource.OpenAsync(path, null));
        Assert.That(error.Message, Does.Contain("Microsoft Excel"));
    }

    [TestCase("xls", 56)]
    [TestCase("xlsx", 51)]
    [Explicit("Requires desktop Microsoft Excel"), Apartment(System.Threading.ApartmentState.STA)]
    public async Task ImportsExcelLayout(string extension, int format)
    {
        string path = Path.Combine(directory, "layout." + extension);
        dynamic excel = Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application", true));
        try
        {
            excel.DisplayAlerts = false;
            dynamic book = excel.Workbooks.Add(-4167); // xlWBATWorksheet
            dynamic first = book.Worksheets[1];
            dynamic second = book.Worksheets.Add(After: first);
            first.Cells[1, 1].Value2 = "Первая";
            first.Cells[200, 1].Value2 = "За пределами области печати";
            first.PageSetup.PrintArea = "$A$1:$D$10";
            first.PageSetup.Orientation = 1;
            second.Cells[1, 1].Value2 = "Вторая";
            second.PageSetup.Orientation = 2;
            book.SaveAs(path, format, AddToMru: false);
            book.Close(false);
        }
        finally { excel.Quit(); }

        byte[] original = File.ReadAllBytes(path);
        var stages = new ImportStages();
        var source = await PdfSource.OpenAsync(path, progress: stages);
        Assert.That(stages, Is.EqualTo(new[] { ImportStage.Converting, ImportStage.Reading }));
        Assert.That(source.PageCount, Is.EqualTo(2));
        source.Selection = "2,1";
        await PdfSource.CombineAsync([source], destination);
        using var pdf = PdfReader.Open(destination, PdfDocumentOpenMode.Import);
        Assert.That(pdf.PageCount, Is.EqualTo(2));
        Assert.That(pdf.Pages[0].Width.Point, Is.GreaterThan(pdf.Pages[0].Height.Point));
        Assert.That(pdf.Pages[1].Width.Point, Is.LessThan(pdf.Pages[1].Height.Point));
        await CheckAlternativeConversion(path, ConversionOptions.XlsToXlsx, ConversionOptions.XlsxNet);
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(original));
    }

    [Test]
    public void MissingWordExplainsWhyDocCannotBeConverted()
    {
        var error = Assert.ThrowsAsync<InvalidOperationException>(() => PdfSource.OpenAsync("a.doc", null));
        Assert.That(error.Message, Does.Contain("DOC").And.Contain("Microsoft Word"));
    }

    [TestCase("doc", 0)]
    [TestCase("docx", 12)]
    [TestCase("rtf", 6)]
    [Explicit("Requires desktop Microsoft Word"), Apartment(System.Threading.ApartmentState.STA)]
    public async Task ImportsWordLayout(string extension, int format)
    {
        string path = Path.Combine(directory, "layout." + extension);
        dynamic word = Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application", true));
        try
        {
            word.DisplayAlerts = 0;
            dynamic document = word.Documents.Add();
            document.PageSetup.Orientation = 1; // wdOrientLandscape
            document.Sections[1].Headers[1].Range.Text = "Заголовок";
            document.Content.Text = "Первая\fВторая";
            document.SaveAs(path, format, AddToRecentFiles: false);
            document.Close(0);
        }
        finally { word.Quit(0); }
        byte[] original = File.ReadAllBytes(path);
        var stages = new ImportStages();
        var source = await PdfSource.OpenAsync(path, progress: stages);
        Assert.That(stages, Is.EqualTo(new[] { ImportStage.Converting, ImportStage.Reading }));
        Assert.That(source.PageCount, Is.EqualTo(2));
        source.Selection = "2";
        await PdfSource.CombineAsync([source], destination);
        using var pdf = PdfReader.Open(destination, PdfDocumentOpenMode.Import);
        Assert.That(pdf.PageCount, Is.EqualTo(1));
        Assert.That(pdf.Pages[0].Width.Point, Is.GreaterThan(pdf.Pages[0].Height.Point));
        Assert.That(pdf.Pages[0].Contents.Elements.Count, Is.Positive);
        if (extension != "rtf")
            await CheckAlternativeConversion(path, ConversionOptions.DocToDocx, ConversionOptions.DocxNet);
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(original));
    }

    [Test]
    public async Task CombinesSelectedDocumentPagesAndPreservesCyrillic()
    {
        string docx = Path.Combine(directory, "test.DOCX");
        using (var zip = ZipFile.Open(docx, ZipArchiveMode.Create))
        using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open()))
            writer.Write("""
                <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                  <w:body>
                    <w:p><w:r><w:t>First</w:t><w:br w:type="page"/><w:t>Лес</w:t></w:r></w:p>
                    <w:sectPr><w:pgSz w:w="10000" w:h="15000"/></w:sectPr>
                  </w:body>
                </w:document>
                """);
        string rtf = Path.Combine(directory, "test.rtf");
        File.WriteAllText(rtf, @"{\rtf1\ansi\ansicpg1251{\fonttbl{\f0 Arial;}}\'cb\'e5\u1089?\page Second}");
        var word = await PdfSource.OpenAsync(docx, null);
        var rich = await PdfSource.OpenAsync(rtf, null);
        Assert.That(word.PageCount, Is.EqualTo(2));
        Assert.That(rich.PageCount, Is.EqualTo(2));
        word.Selection = "2";
        rich.Selection = "2,1";
        await PdfSource.CombineAsync([word, rich], destination);
        using var pdf = PdfReader.Open(destination, PdfDocumentOpenMode.Modify);
        Assert.That(pdf.PageCount, Is.EqualTo(3));
        Assert.That(pdf.Pages[0].Width.Point, Is.EqualTo(500));
        Assert.That(pdf.Pages[1].Width.Point, Is.EqualTo(595));
        string Content(int page) => System.Text.Encoding.ASCII.GetString(pdf.Pages[page].Contents.CreateSingleContent().Stream.Value);
        string Glyphs(int page) => System.Text.RegularExpressions.Regex.Match(Content(page), @"<[0-9A-Fa-f]+>").Value;
        Assert.That(Glyphs(0), Is.Not.Empty);
        Assert.That(Glyphs(2), Is.EqualTo(Glyphs(0)));
        Assert.That(Glyphs(1), Is.Not.EqualTo(Glyphs(0)));
    }

    [Test]
    public async Task RechecksPaginationBeforeSaving()
    {
        string path = Path.Combine(directory, "long.rtf");
        File.WriteAllText(path, @"{\rtf1 " + new string('x', 10000) + "}");
        var source = await PdfSource.OpenAsync(path, null);
        Assert.That(source.PageCount, Is.GreaterThan(1));
        File.WriteAllText(path, @"{\rtf1 short}");
        Assert.ThrowsAsync<InvalidDataException>(() => PdfSource.CombineAsync([source], destination));
        Assert.That(File.Exists(destination), Is.False);
    }

    [TestCase("broken.docx", "bad")]
    [TestCase("broken.rtf", @"{\rtf1 missing brace")]
    [TestCase("broken.rtf", "plain")]
    public void RejectsMalformedDocuments(string name, string content)
    {
        string path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        Assert.ThrowsAsync<InvalidDataException>(() => PdfSource.OpenAsync(path, null));
    }
}
