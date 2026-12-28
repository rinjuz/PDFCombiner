using System.Runtime.InteropServices;

namespace PDFCombiner.Core;

internal sealed class OfficeConverter : IDisposable
{
    public string PdfPath { get; } = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");

    private OfficeConverter() { }

    public static bool IsWorkbook(string path) => Path.GetExtension(path).ToLowerInvariant() is ".xls" or ".xlsx";
    public static bool IsPresentation(string path) => Path.GetExtension(path).ToLowerInvariant() is ".ppt" or ".pptx";

    public static Type? GetApplicationType(string path)
    {
        if (IsWorkbook(path)) return Type.GetTypeFromProgID("Excel.Application");
        if (IsPresentation(path)) return Type.GetTypeFromProgID("PowerPoint.Application");
        return DocumentSource.Supports(path) ? Type.GetTypeFromProgID("Word.Application") : null;
    }

    public void Dispose() => File.Delete(PdfPath);

    public static async Task<OfficeConverter> ExportAsync(string path, Type officeType)
    {
        var export = new OfficeConverter();
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                if (IsWorkbook(path)) ExportWorkbook(path, export.PdfPath, officeType);
                else if (IsPresentation(path)) ExportPresentation(path, export.PdfPath, officeType);
                else ExportDocument(path, export.PdfPath, officeType);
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

    private static void ExportDocument(string source, string destination, Type wordType)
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

    private static void ExportWorkbook(string source, string destination, Type excelType)
    {
        const int xlTypePDF = 0, msoAutomationSecurityForceDisable = 3;
        dynamic? excel = null, workbooks = null, workbook = null;
        try
        {
            try { excel = Activator.CreateInstance(excelType)!; }
            catch (COMException ex)
            {
                throw new InvalidOperationException(Labels.Current.ExcelRequired, ex);
            }
            excel.DisplayAlerts = false;
            excel.EnableEvents = false;
            excel.AutomationSecurity = msoAutomationSecurityForceDisable;
            workbooks = excel.Workbooks;
            workbook = workbooks.Open(source, UpdateLinks: 0, ReadOnly: true, Password: "",
                IgnoreReadOnlyRecommended: true, Notify: false, AddToMru: false);
            // Let Excel paginate all printable sheets using their saved page settings.
            workbook.ExportAsFixedFormat(xlTypePDF, destination, IgnorePrintAreas: false, OpenAfterPublish: false);
        }
        finally
        {
            try { workbook?.Close(false); }
            finally
            {
                try { excel?.Quit(); }
                finally
                {
                    Release((object?)workbook);
                    Release((object?)workbooks);
                    Release((object?)excel);
                }
            }
        }
    }

    private static void ExportPresentation(string source, string destination, Type powerPointType)
    {
        const int ppSaveAsPDF = 32, msoAutomationSecurityForceDisable = 3;
        dynamic? app = null, presentations = null, presentation = null;
        try
        {
            try { app = Activator.CreateInstance(powerPointType)!; }
            catch (COMException ex)
            {
                throw new InvalidOperationException(Labels.Current.PowerPointRequired, ex);
            }

            presentations = app.Presentations;
            // PowerPoint can share the user's running instance. Open a hidden copy and
            // restore the application setting immediately after opening it.
            int security = app.AutomationSecurity;
            try
            {
                app.AutomationSecurity = msoAutomationSecurityForceDisable;
                presentation = presentations.Open(source, ReadOnly: -1, Untitled: -1, WithWindow: 0);
            }
            finally { app.AutomationSecurity = security; }

            presentation.SaveAs(destination, ppSaveAsPDF);
        }
        finally
        {
            try { presentation?.Close(); }
            finally
            {
                Release((object?)presentation);
                Release((object?)presentations);
                Release((object?)app);
            }
        }
    }

    private static void Release(object? value)
    {
        if (value != null) Marshal.FinalReleaseComObject(value);
    }
}
