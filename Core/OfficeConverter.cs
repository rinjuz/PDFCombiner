using System.Runtime.InteropServices;

namespace PDFCombiner.Core;

internal sealed class OfficeConverter : IDisposable
{
    private static readonly object PowerPointLock = new();
    private readonly string? intermediate;
    private readonly string? pdf;
    public string OutputPath => pdf ?? intermediate!;

    private readonly IProgress<ImportStage>? progress;

    private OfficeConverter(string? extension, bool builtIn, IProgress<ImportStage>? progress)
    {
        this.progress = progress;
        string stem = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        if (extension != null) intermediate = stem + extension;
        if (!builtIn) pdf = stem + ".pdf";
    }

    public static bool IsWorkbook(string path) => Path.GetExtension(path).ToLowerInvariant() is ".xls" or ".xlsx";
    public static bool IsPresentation(string path) => Path.GetExtension(path).ToLowerInvariant() is ".ppt" or ".pptx";

    public static Type? GetApplicationType(string path)
    {
        if (IsWorkbook(path)) return Type.GetTypeFromProgID("Excel.Application");
        if (IsPresentation(path)) return Type.GetTypeFromProgID("PowerPoint.Application");
        return DocumentSource.Supports(path) ? Type.GetTypeFromProgID("Word.Application") : null;
    }

    public void Dispose()
    {
        try { if (intermediate != null) File.Delete(intermediate); }
        finally { if (pdf != null) File.Delete(pdf); }
    }

    public static async Task<OfficeConverter?> ExportAsync(string path, Type officeType,
        string? extension, bool builtIn, CancellationToken token, IProgress<ImportStage>? progress)
    {
        var export = new OfficeConverter(extension, builtIn, progress);
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                token.ThrowIfCancellationRequested();
                progress?.Report(extension == null ? ImportStage.Converting : new ImportStage(extension[1..].ToUpperInvariant()));
                if (IsWorkbook(path)) export.ExportWorkbook(path, officeType, token);
                else if (IsPresentation(path))
                {
                    lock (PowerPointLock)
                    {
                        token.ThrowIfCancellationRequested();
                        export.ExportPresentation(path, officeType, token);
                    }
                }
                else export.ExportDocument(path, officeType, token);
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

    private void ReportPdfAfterIntermediate()
    {
        if (intermediate != null && pdf != null) progress?.Report(ImportStage.Converting);
    }

    private void ExportDocument(string source, Type wordType, CancellationToken token)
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
            token.ThrowIfCancellationRequested();
            if (intermediate != null) document.SaveAs(intermediate, 12, AddToRecentFiles: false); // wdFormatXMLDocument
            token.ThrowIfCancellationRequested();
            ReportPdfAfterIntermediate();
            if (pdf != null) document.ExportAsFixedFormat(pdf, wdExportFormatPDF, OpenAfterExport: false);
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

    private void ExportWorkbook(string source, Type excelType, CancellationToken token)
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
            token.ThrowIfCancellationRequested();
            if (intermediate != null) workbook.SaveAs(intermediate, 51, AddToMru: false); // xlOpenXMLWorkbook
            token.ThrowIfCancellationRequested();
            // Let Excel paginate all printable sheets using their saved page settings.
            ReportPdfAfterIntermediate();
            if (pdf != null) workbook.ExportAsFixedFormat(xlTypePDF, pdf, IgnorePrintAreas: false, OpenAfterPublish: false);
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

    private void ExportPresentation(string source, Type powerPointType, CancellationToken token)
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

            token.ThrowIfCancellationRequested();
            if (intermediate != null) presentation.SaveAs(intermediate, 24); // ppSaveAsOpenXMLPresentation
            token.ThrowIfCancellationRequested();
            ReportPdfAfterIntermediate();
            if (pdf != null) presentation.SaveAs(pdf, ppSaveAsPDF);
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
