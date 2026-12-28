# PDFCombiner

[English](../README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português](README.pt.md) · [Українська](README.uk.md) · [简体中文](README.zh.md) · **日本語** · [한국어](README.ko.md)

PDFCombiner は、複数の PDF や画像を 1 つの PDF にまとめる **Windows 用の無料アプリ**です。必要なページを選び、好きな順番に並べて保存できます。

**ファイルはお使いのパソコン内で処理されます。** PDFCombiner はファイルをサーバーに送信せずに変換・結合します。アプリには **ファイルサイズの上限がありません**。大きな文書を処理する場合は、より多くのメモリとディスクの空き容量が必要になることがあります。

![PDFCombiner — 3 つの PDF からページを選択](screenshots/ja.png)

**対応形式** · PDF, DOCX, DOC, RTF, XLS, XLSX, PPT, PPTX, JPEG (JPG, JFIF), PNG, BMP, GIF (最初のフレームのみ), 複数ページの TIFF.

Microsoft Word がインストールされている場合は、Word でレイアウトを維持したまま DOC、DOCX、RTF を直接 PDF に変換します。Word がない場合、DOCX と RTF の書式は簡略化されます。DOC には Word が必要です。

Word での処理に時間がかかる場合は、設定の **RTF ファイルに Microsoft Word を使用する** をオフにします。一覧の RTF ファイルは簡略化された書式で再読み込みされます。

XLS と XLSX には Microsoft Excel が必要です。各シートの印刷範囲とページ設定を維持して出力します。

PPT と PPTX には Microsoft PowerPoint が必要です。スライドのサイズとレイアウトを維持したまま PDF に変換します。

## PDF の作成手順

1. ファイルをウィンドウにドロップするか、**ファイルを追加** をクリックします。
2. 行をドラッグしてファイルを並べ替えます。
3. 全ページを含めるには **対象ページ** を空欄にします。`1, 3-5` と入力すると、1、3、4、5 ページが選択されます。範囲は昇順で指定し、同じ行でページ番号が重複しないようにしてください。
4. **PDF を作成…** をクリックして新しいファイル名を指定します。**開く** をクリックすると結果を確認できます。

## 言語とテーマ

**PDF を結合** の横にある歯車をクリックします。初期設定ではどちらも Windows の設定に従います。言語は 11 言語から、テーマはライトとダークから個別に選択できます。設定は保存されます。Windows の表示言語が未対応の場合は英語になります。

## ビルドとテスト

Windows に .NET 10 SDK と WinUI 3 用の Windows App SDK 開発ツールをインストールします。リポジトリのルートで PowerShell を開き、次のコマンドを実行します。

```powershell
dotnet build PDFCombiner.csproj -p:Platform=x64
dotnet test PdfCombinerUnitTests
```

---

[MIT ライセンス](../LICENSE) · [サードパーティに関する通知](../ThirdPartyNotices.txt)
