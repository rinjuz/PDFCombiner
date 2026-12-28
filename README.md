# PDFCombiner

**English** · [Русский](docs/README.ru.md) · [Deutsch](docs/README.de.md) · [Français](docs/README.fr.md) · [Español](docs/README.es.md) · [Italiano](docs/README.it.md) · [Português](docs/README.pt.md) · [Українська](docs/README.uk.md) · [简体中文](docs/README.zh.md) · [日本語](docs/README.ja.md) · [한국어](docs/README.ko.md)

PDFCombiner is a **free Windows app** that combines PDFs, text documents, spreadsheets, presentations and images into a single PDF. Pick the pages you need, arrange them in order, and save the result.

**Your files stay on your computer.** PDFCombiner converts and merges files locally without uploading them to a server. The app sets **no file size limit**. Large documents may require more memory and free disk space.

![PDFCombiner — Selecting pages from three PDFs](docs/screenshots/en.png)

**Supported formats** · PDF, DOCX, DOC, RTF, XLS, XLSX, PPT, PPTX, JPEG (JPG, JFIF), PNG, BMP, GIF (first frame only), multipage TIFF.

When Microsoft Word is installed, PDFCombiner uses it to export DOC, DOCX and RTF directly to PDF, preserving the layout. Without Word, DOCX and RTF use simplified formatting and page breaks may change. DOC requires Word.

If Word is slow with RTF files, clear **Use Microsoft Word for RTF files** in Settings. The built-in reader uses simplified formatting. Changing the setting reloads RTF files already in the list and rechecks page ranges.

XLS and XLSX require Microsoft Excel. Excel exports the workbook using each sheet's saved print area and page layout.

PPT and PPTX require Microsoft PowerPoint. PowerPoint preserves the slide size and layout when saving to PDF.

## Create a PDF

1. Drop files into the window or click **Add files**. All files appear immediately. Each row shows its processing stage, and the footer tracks the whole batch. You can select pages as soon as a row is ready.
2. Drag rows to change the file order.
3. Leave **Pages to include** blank for all pages. Enter `1, 3-5` to include pages 1, 3, 4 and 5. Use ascending ranges and avoid duplicates within a row.
4. Click **Create PDF…** and choose a new file name. Click **Open** to review the result.

## Language and theme

Click the gear next to **Combine PDFs**. Both settings follow Windows by default. Choose one of 11 languages and a light or dark theme independently. The app remembers your choices and uses English if your Windows language is unavailable.

## Build and test

On Windows, install the .NET 10 SDK and Windows App SDK development tools for WinUI 3. Run these commands from the repository root in PowerShell.

```powershell
dotnet build PDFCombiner.csproj -p:Platform=x64
dotnet test PdfCombinerUnitTests
```

---

[MIT license](LICENSE) · [Third-party notices](ThirdPartyNotices.txt)
