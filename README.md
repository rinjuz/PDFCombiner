# PDFCombiner

**English** · [Русский](docs/README.ru.md) · [Deutsch](docs/README.de.md) · [Français](docs/README.fr.md) · [Español](docs/README.es.md) · [Italiano](docs/README.it.md) · [Português](docs/README.pt.md) · [Українська](docs/README.uk.md) · [简体中文](docs/README.zh.md) · [日本語](docs/README.ja.md) · [한국어](docs/README.ko.md)

PDFCombiner is a **free Windows app** that combines PDFs, text documents, spreadsheets, presentations and images into a single PDF. Pick the pages you need, arrange them in order, and save the result.

**Your files stay on your computer.** PDFCombiner converts and merges files locally without uploading them to a server. The app sets **no file size limit**. Large documents may require more memory and free disk space.

![PDFCombiner — Selecting pages from three PDFs](docs/screenshots/en.png)

**Supported formats** · PDF, DOCX, DOC, RTF, XLS, XLSX, PPT, PPTX, JPEG (JPG, JFIF), PNG, BMP, GIF (first frame only), multipage TIFF.

All conversion options are off by default. Word, Excel and PowerPoint export directly to PDF for better layout fidelity. In **Settings → File conversion**, enable faster .NET rendering separately for DOC/DOCX, XLS/XLSX, PPT/PPTX or RTF. Layout can change significantly.

For example, **DOC → DOCX → PDF (.NET)** uses Word to create a temporary DOCX from a DOC file. .NET reads DOCX files directly. The same applies to Excel and PowerPoint. Without Word, DOCX and RTF automatically use .NET. Spreadsheet formulas are not recalculated, and charts, print settings and slide themes may be lost.

During import, **Skip** skips the current file. **Stop** cancels the rest of the batch. Files marked **Not loaded** stay in the list and are excluded from the PDF. Changing their conversion method retries them. Completed files keep their original conversion settings.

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

### Portable version for Windows x64

Run `.\installer\Build-Portable.ps1` in PowerShell from the repository root. The ZIP file appears in `installer\dist`.

Extract the entire archive to a writable folder and run `PDFCombiner.exe`. Keep `portable.flag` next to the executable so the app saves preferences in `settings.txt` in the same folder. Copy the whole folder to move the app and its preferences to another computer.

### Windows x64 installer

Install Inno Setup 7 and run these commands in PowerShell from the repository root.

```powershell
dotnet publish PDFCombiner.csproj -c Release -p:Platform=x64 -p:PublishProfile=FolderProfile --self-contained true
& "$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe" installer\PDFCombiner.iss
```

The setup EXE appears in `installer\dist`. It includes .NET and the Windows App SDK, installs PDFCombiner for the current user, and creates a Start menu shortcut.

---

[MIT license](LICENSE) · [Third-party notices](ThirdPartyNotices.txt)
