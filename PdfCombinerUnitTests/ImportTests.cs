using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PDFCombiner.Core;
using PDFCombiner.ViewModels;

namespace PdfCombinerUnitTests;

public class ImportTests
{
    private string directory;
    private string rtf;

    [SetUp]
    public void SetUp()
    {
        directory = Directory.CreateTempSubdirectory().FullName;
        rtf = Path.Combine(directory, "pages.RTF");
        File.WriteAllText(rtf, @"{\rtf1 First\page Second}");
    }

    [TearDown]
    public void CleanUp() => Directory.Delete(directory, recursive: true);

    [Test]
    public async Task QueuesEntireBatchBeforeReadingAndContinuesAfterErrors()
    {
        var vm = new MainPageViewModel();
        var progress = new List<double>();
        bool queued = false, firstReady = false;
        vm.Files.CollectionChanged += (_, _) =>
        {
            if (vm.Files.Count == 3)
                queued = vm.Files.All(row => row.IsPending && row.Stage == Labels.Current.Queued)
                    && vm.IsImporting && !vm.CanSave;
        };
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(vm.BatchProgress)) return;
            progress.Add(vm.BatchProgress);
            if (progress.Count == 1)
            {
                firstReady = vm.Files[0].IsReady && vm.Files[1].IsPending && !vm.CanSave;
                vm.Files[0].Selection = "2";
            }
        };
        var errors = await vm.ImportAsync([rtf, Path.Combine(directory, "missing.rtf"), rtf], ConversionOptions.RtfNet);
        Assert.That(queued && firstReady, Is.True);
        Assert.That(progress, Is.EqualTo(new[] { 1d / 3, 2d / 3, 1d }));
        Assert.That(errors.Single(), Does.Contain("missing.rtf"));
        Assert.That(vm.Files.Count, Is.EqualTo(2));
        Assert.That(vm.Files.Sum(row => row.Count), Is.EqualTo(3));
        Assert.That(vm.CanSave && vm.IsIdle, Is.True);
        Assert.That(vm.Status, Is.EqualTo(string.Format(Labels.Current.Summary, 2, 3)));
    }

    [Test]
    public async Task SkipRemovesOnlyCurrentFile()
    {
        var vm = new MainPageViewModel();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.Status) && vm.Status.StartsWith("2 / 3")) vm.Skip();
        };
        var errors = await vm.ImportAsync([rtf, Path.Combine(directory, "skip.rtf"), rtf], ConversionOptions.RtfNet);
        Assert.That(errors, Is.Empty);
        Assert.That(vm.Files.Count, Is.EqualTo(2));
        Assert.That(vm.Files.All(r => r.IsReady && r.FilePath == rtf), Is.True);
        Assert.That(vm.IsIdle && vm.CanSave, Is.True);
    }

    [Test]
    public async Task StopKeepsCompletedRowsAndAllowsNextBatch()
    {
        var vm = new MainPageViewModel();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.Status) && vm.Status.StartsWith("2 / 3")) vm.Stop();
        };
        var errors = await vm.ImportAsync([rtf, rtf, rtf], ConversionOptions.RtfNet);
        Assert.That(errors, Is.Empty);
        Assert.That(vm.Files.Single().IsReady && vm.CanSave && vm.IsIdle, Is.True);
        Assert.That(await vm.ImportAsync([rtf], ConversionOptions.RtfNet), Is.Empty);
        Assert.That(vm.Files.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task StopDuringSettingsReloadRestoresExistingSources()
    {
        string path = Path.Combine(directory, "book.xlsx");
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            void Part(string name, string xml)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                writer.Write(xml);
            }
            Part("xl/workbook.xml", """<workbook xmlns:r="urn:rels"><sheets><sheet name="Test" r:id="r1"/></sheets></workbook>""");
            Part("xl/_rels/workbook.xml.rels", """<Relationships><Relationship Id="r1" Target="worksheets/sheet1.xml"/></Relationships>""");
            Part("xl/worksheets/sheet1.xml", """<worksheet><sheetData><row><c r="A1"><v>123</v></c></row></sheetData></worksheet>""");
        }
        var vm = new MainPageViewModel();
        Assert.That(await vm.ImportAsync([path, path], ConversionOptions.XlsxNet), Is.Empty);
        var sources = vm.Files.Select(row => row.Source).ToArray();
        vm.Files[0].Selection = "1";
        bool stopped = false;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.Status) && vm.IsImporting)
            {
                stopped = true;
                vm.Stop();
            }
        };
        Assert.That(await vm.ReloadAsync(ConversionOptions.Default), Is.Empty);
        Assert.That(stopped && vm.CanSave && vm.IsIdle, Is.True);
        Assert.That(vm.Files.Select(row => row.Source), Is.EqualTo(sources));
        Assert.That(vm.Files[0].Selection, Is.EqualTo("1"));
    }

    [Test]
    public async Task ReloadKeepsSelectionAndRevalidatesPageCount()
    {
        var vm = new MainPageViewModel();
        Assert.That(await vm.ImportAsync([rtf], ConversionOptions.RtfNet), Is.Empty);
        var row = vm.Files.Single();
        row.Selection = "2";
        File.WriteAllText(rtf, @"{\rtf1 Short}");
        row.Queue();
        row.Complete(await PdfSource.OpenAsync(rtf, ConversionOptions.RtfNet));
        vm.Refresh();
        Assert.That(row.Pages, Is.EqualTo("1"));
        Assert.That(row.Selection, Is.EqualTo("2"));
        Assert.That(row.HasError, Is.True);
        Assert.That(vm.CanSave, Is.False);
        row.Selection = "1";
        Assert.That(vm.CanSave, Is.True);
    }

    [Test]
    public async Task BuiltInRtfSkipsOfficeForImportAndSave()
    {
        // A custom width verifies that the built-in renderer is retained at save time.
        File.WriteAllText(rtf, @"{\rtf1\paperw10000 Text}");
        var stages = new ImportStages();
        var source = await PdfSource.OpenAsync(rtf, useWordForRtf: false, progress: stages);
        Assert.That(stages, Is.EqualTo(new[] { ImportStage.Reading }));
        string path = Path.Combine(directory, "result.pdf");
        await PdfSource.CombineAsync([source], path);
        using var pdf = PdfSharp.Pdf.IO.PdfReader.Open(path, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        Assert.That(pdf.Pages[0].Width.Point, Is.EqualTo(500));
    }
}

internal sealed class ImportStages : List<ImportStage>, System.IProgress<ImportStage>
{
    public void Report(ImportStage value) => Add(value);
}
