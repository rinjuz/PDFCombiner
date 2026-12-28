using System.Runtime.InteropServices;

namespace PDFCombiner.Core;

internal sealed class WordConverter : IDisposable
{
    public string PdfPath { get; } = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");

    private WordConverter() { }

    public void Dispose() => File.Delete(PdfPath);

    public static async Task<WordConverter> ExportAsync(string path, Type wordType)
    {
        var export = new WordConverter();
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                Convert(path, export.PdfPath, wordType);
                completion.SetResult();
            }
            catch (Exception ex) { completion.SetException(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        try
        {
            await completion.Task;
            return export;
        }
        catch
        {
            export.Dispose();
            throw;
        }
    }

    private static void Convert(string source, string destination, Type wordType)
    {
        const int wdExportFormatPDF = 17, wdDoNotSaveChanges = 0, msoAutomationSecurityForceDisable = 3;
        dynamic? word = null, documents = null, document = null;
        try
        {
            word = Activator.CreateInstance(wordType)!;
            word.DisplayAlerts = 0;
            word.AutomationSecurity = msoAutomationSecurityForceDisable;
            documents = word.Documents;

            document = documents.Open(source, ConfirmConversions: false, ReadOnly: true,
                AddToRecentFiles: false, PasswordDocument: "", Visible: false, NoEncodingDialog: true);
            document.ExportAsFixedFormat(destination, wdExportFormatPDF, OpenAfterExport: false);
        }
        finally
        {
            try { document?.Close(wdDoNotSaveChanges); }
            finally
            {
                try { word?.Quit(wdDoNotSaveChanges); }
                finally
                {
                    Release((object?)document);
                    Release((object?)documents);
                    Release((object?)word);
                }
            }
        }
    }

    private static void Release(object? value)
    {
        if (value != null) Marshal.FinalReleaseComObject(value);
    }
}
