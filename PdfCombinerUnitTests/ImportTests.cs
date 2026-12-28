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
    public async Task StopSavingKeepsSelectionAndAllowsRetry()
    {
        var vm = new MainPageViewModel();
        await vm.ImportAsync([rtf], ConversionOptions.RtfNet);
        vm.Files[0].Selection = "2";
        string destination = Path.Combine(directory, "result.pdf");
        bool stopped = false;
        vm.PropertyChanged += (_, e) =>
        {
            if (stopped || e.PropertyName != nameof(vm.Status) || vm.Status != Labels.Current.Creating) return;
            stopped = true;
            Assert.That(vm.IsSaving && vm.IsBusy && !vm.CanSave && !vm.IsImporting && !vm.CanEditFiles, Is.True);
            vm.Stop();
            Assert.That(vm.CanStop, Is.False);
        };
        await vm.SaveAsync(destination);
        Assert.That(stopped && vm.IsIdle && vm.CanSave && !vm.CanOpen && vm.CanStop && vm.CanEditFiles, Is.True);
        Assert.That(File.Exists(destination), Is.False);
        Assert.That(vm.Files[0].Selection, Is.EqualTo("2"));
        await vm.SaveAsync(destination);
        Assert.That(vm.SavedPath, Is.EqualTo(destination));
        Assert.That((await PdfSource.OpenAsync(destination)).PageCount, Is.EqualTo(1));
    }

    [Test]
    public async Task SkipKeepsCurrentFileOutOfResult()
    {
        var vm = new MainPageViewModel();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.Status) && vm.Status.StartsWith("2 / 3")) vm.Skip();
        };
        var errors = await vm.ImportAsync([rtf, Path.Combine(directory, "skip.rtf"), rtf], ConversionOptions.RtfNet);
        Assert.That(errors, Is.Empty);
        Assert.That(vm.Files.Count, Is.EqualTo(3));
        var skipped = vm.Files[1];
        Assert.That(skipped.Stage, Is.EqualTo(Labels.Current.NotLoaded));
        Assert.That(skipped.CanRemove && !skipped.IsReady && !skipped.IsPending, Is.True);
        Assert.That(vm.ReadySources, Is.EqualTo(new[] { vm.Files[0].Source, vm.Files[2].Source }));
        Assert.That(vm.Status, Is.EqualTo(string.Format(Labels.Current.Summary, 2, 4)));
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
        Assert.That(vm.Files[0].IsReady && vm.CanSave && vm.IsIdle, Is.True);
        Assert.That(await vm.ImportAsync([rtf], ConversionOptions.RtfNet), Is.Empty);
        Assert.That(vm.Files.Count, Is.EqualTo(4));
        Assert.That(vm.Files.Select(r => r.IsReady), Is.EqualTo(new[] { true, false, false, true }));
        Assert.That(vm.Files.All(r => !r.IsPending), Is.True);
    }

    [TestCase("a.DOC", ".docx", ConversionOptions.DocxNet)]
    [TestCase("a.xls", ".xlsx", ConversionOptions.XlsxNet)]
    [TestCase("a.ppt", ".pptx", ConversionOptions.PptxNet)]
    public void OneOptionControlsBothFormats(string path, string intermediate, ConversionOptions option)
    {
        var modern = path + "x";
        foreach (string file in new[] { path, modern })
        {
            var app = OfficeConverter.GetApplicationType(file);
            bool fallback = file == modern && option == ConversionOptions.DocxNet && app == null;
            Assert.That(ConversionPlan.For(file, ConversionOptions.Default),
                Is.EqualTo(new ConversionPlan(app, null, fallback)));
            bool legacy = file == path;
            Assert.That(ConversionPlan.For(file, option),
                Is.EqualTo(new ConversionPlan(legacy ? app : null, legacy ? intermediate : null, true)));
        }
    }

    [Test]
    public async Task RetryCanBeSkippedAndStoppedAgain()
    {
        var vm = new MainPageViewModel();
        var attempts = new List<string>();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(vm.Status) || !vm.IsImporting) return;
            attempts.Add(vm.Status);
            if (attempts.Count == 2) vm.Skip();
            else vm.Stop();
        };
        Assert.That(await vm.ImportAsync(["a.doc", "b.xlsx", "c.doc", "d.pdf"], 0), Is.Empty);
        Assert.That(vm.CanSave, Is.False);
        Assert.That(await vm.ReloadAsync(ConversionOptions.PptxNet), Is.Empty);
        Assert.That(attempts.Count, Is.EqualTo(1));
        Assert.That(await vm.ReloadAsync(ConversionOptions.DocxNet), Is.Empty);
        Assert.That(attempts[1], Does.Contain("a.doc"));
        Assert.That(attempts[2], Does.Contain("c.doc"));
        Assert.That(await vm.ReloadAsync(ConversionOptions.DocxNet | ConversionOptions.PptxNet), Is.Empty);
        Assert.That(attempts.Count, Is.EqualTo(3));
        Assert.That(await vm.ReloadAsync(ConversionOptions.DocxNet | ConversionOptions.XlsxNet), Is.Empty);
        Assert.That(attempts.Count, Is.EqualTo(4));
        Assert.That(vm.Files.Count, Is.EqualTo(4));
        Assert.That(vm.Files.All(r => !r.IsReady && !r.IsPending && r.Source == null), Is.True);
    }

    [Test]
    public async Task SettingsRetryOnlyUnloadedRowsAndKeepCompletedSources()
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
        Assert.That(await vm.ImportAsync([path], ConversionOptions.XlsxNet), Is.Empty);
        var source = vm.Files[0].Source;
        vm.Files[0].Selection = "1";
        Assert.That(await vm.ReloadAsync(ConversionOptions.Default), Is.Empty);
        Assert.That(vm.Files[0].Source, Is.SameAs(source));
        void StopOnRead(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(vm.Status) && vm.IsImporting) vm.Stop();
        }
        vm.PropertyChanged += StopOnRead;
        Assert.That(await vm.ImportAsync([path, path], ConversionOptions.Default), Is.Empty);
        vm.PropertyChanged -= StopOnRead;
        var rows = vm.Files.ToArray();
        Assert.That(vm.ReadySources.Count(), Is.EqualTo(1));
        Assert.That(await vm.ReloadAsync(ConversionOptions.XlsxNet), Is.Empty);
        Assert.That(vm.Files, Is.EqualTo(rows));
        Assert.That(vm.ReadySources.Count(), Is.EqualTo(3));
        Assert.That(vm.Files[0].Source, Is.SameAs(source));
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
        row.Queue(ConversionOptions.RtfNet);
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
