using System.Runtime.InteropServices;

namespace PDFCombiner.Core;

internal static class WordConverter
{
    public static async Task ReadDocAsync(string path, DocumentSource target)
    {
        string temporary = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.docx");
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                Convert(path, temporary, Type.GetTypeFromProgID("Word.Application"));
                completion.SetResult();
            }
            catch (Exception ex) { completion.SetException(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        try
        {
            await completion.Task;
            DocxReader.Read(temporary, target);
        }
        finally { File.Delete(temporary); }
    }

    internal static void Convert(string source, string destination, Type? wordType)
    {
        const int wdFormatXMLDocument = 12, wdDoNotSaveChanges = 0, msoAutomationSecurityForceDisable = 3;
        dynamic? word = null, documents = null, document = null;
        try
        {
            try
            {
                if (wordType == null) throw new InvalidOperationException(Labels.Current.WordRequired);
                word = Activator.CreateInstance(wordType)!;
                word.DisplayAlerts = 0;
                word.AutomationSecurity = msoAutomationSecurityForceDisable;
                documents = word.Documents;
            }
            catch (COMException ex)
            {
                throw new InvalidOperationException(Labels.Current.WordRequired, ex);
            }

            document = documents.Open(source, ConfirmConversions: false, ReadOnly: true,
                AddToRecentFiles: false, PasswordDocument: "", Visible: false, NoEncodingDialog: true);
            document.SaveAs(destination, wdFormatXMLDocument, AddToRecentFiles: false);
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
