# PDFCombiner

[English](../README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português](README.pt.md) · [Українська](README.uk.md) · **简体中文** · [日本語](README.ja.md) · [한국어](README.ko.md)

PDFCombiner 是一款**免费的 Windows 应用**，可以将多个 PDF 和图片合并为一个 PDF。选择所需的页面，调整顺序，然后保存即可。

**文件始终保留在你的电脑上。** PDFCombiner 在本地转换和合并文件，不会将文件上传到服务器。应用**不限制文件大小**。处理大型文档时，可能需要更多内存和可用磁盘空间。

![PDFCombiner — 从三个 PDF 中选择页面](screenshots/zh.png)

**支持的格式** · PDF, DOCX, DOC, RTF, XLS, XLSX, PPT, PPTX, JPEG (JPG, JFIF), PNG, BMP, GIF (仅第一帧), 多页 TIFF.

如果安装了 Microsoft Word，程序会使用它将 DOC、DOCX 和 RTF 直接导出为 PDF，保留原始排版。未安装 Word 时，DOCX 和 RTF 使用简化格式。DOC 需要 Word。

如果 Word 处理 RTF 文件较慢，请在设置中取消勾选 **使用 Microsoft Word 处理 RTF 文件**。列表中的 RTF 文件将以简化格式重新加载。

XLS 和 XLSX 需要 Microsoft Excel。导出时保留每个工作表的打印区域和页面设置。

PPT 和 PPTX 需要 Microsoft PowerPoint。导出为 PDF 时保留幻灯片的尺寸和布局。

## 创建 PDF

1. 将文件拖入窗口，或点击 **添加文件**。
2. 拖动行来调整文件顺序。
3. 将 **选择页面** 留空即可保留全部页面。输入 `1, 3-5` 可选取第 1、3、4、5 页。页码范围须按升序填写，同一行内不能重复选择同一页。
4. 点击 **创建 PDF…** 并指定新文件名。点击 **打开** 查看结果。

## 语言和主题

点击 **合并 PDF** 旁的齿轮图标。语言和主题默认跟随 Windows，也可以分别从 11 种语言和浅色、深色两种主题中选择。应用会记住你的选择。如果不支持 Windows 当前的语言，应用将使用英语。

## 构建和测试

在 Windows 上安装 .NET 10 SDK 和适用于 WinUI 3 的 Windows App SDK 开发工具。在仓库根目录下打开 PowerShell 并执行以下命令。

```powershell
dotnet build PDFCombiner.csproj -p:Platform=x64
dotnet test PdfCombinerUnitTests
```

---

[MIT 许可证](../LICENSE) · [第三方声明](../ThirdPartyNotices.txt)
