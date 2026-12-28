using System.Collections.Generic;
using System.IO;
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
        var errors = await vm.ImportAsync([rtf, Path.Combine(directory, "missing.rtf"), rtf], false);
        Assert.That(queued && firstReady, Is.True);
        Assert.That(progress, Is.EqualTo(new[] { 1d / 3, 2d / 3, 1d }));
        Assert.That(errors.Single(), Does.Contain("missing.rtf"));
        Assert.That(vm.Files.Count, Is.EqualTo(2));
        Assert.That(vm.Files.Sum(row => row.Count), Is.EqualTo(3));
        Assert.That(vm.CanSave && vm.IsIdle, Is.True);
        Assert.That(vm.Status, Is.EqualTo(string.Format(Labels.Current.Summary, 2, 3)));
    }

    [Test]
    public async Task ReloadKeepsSelectionAndRevalidatesPageCount()
    {
        var vm = new MainPageViewModel();
        Assert.That(await vm.ImportAsync([rtf], false), Is.Empty);
        var row = vm.Files.Single();
        row.Selection = "2";
        File.WriteAllText(rtf, @"{\rtf1 Short}");
        Assert.That(await vm.ReloadRtfAsync(false), Is.Empty);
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
