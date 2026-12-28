# PDFCombiner

[English](../README.md) · [Русский](README.ru.md) · **Deutsch** · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português](README.pt.md) · [Українська](README.uk.md) · [简体中文](README.zh.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Mit PDFCombiner für Windows lassen sich PDFs und Bilder zu einer PDF-Datei zusammenfügen. Wählen Sie für jede Datei die Seiten und ihre Reihenfolge aus. Die Verarbeitung erfolgt lokal auf Ihrem Computer.

![PDFCombiner — Seitenauswahl aus drei PDF-Dateien](screenshots/de.png)

**Unterstützte Formate** · PDF, JPEG (JPG, JFIF), PNG, BMP, GIF (nur das erste Bild), mehrseitige TIFF-Dateien.

## PDF erstellen

1. Ziehen Sie Dateien ins Fenster oder klicken Sie auf **Dateien hinzufügen**.
2. Ziehen Sie die Zeilen in die gewünschte Reihenfolge.
3. Lassen Sie **Seitenauswahl** für alle Seiten leer. Mit `1, 3-5` übernehmen Sie die Seiten 1, 3, 4 und 5. Geben Sie Bereiche aufsteigend an und vermeiden Sie doppelte Seiten pro Zeile.
4. Klicken Sie auf **PDF erstellen…** und wählen Sie einen neuen Dateinamen. Mit **Öffnen** prüfen Sie das Ergebnis.

## Sprache und Design

Klicken Sie auf das Zahnrad neben **PDFs verbinden**. Standardmäßig gelten die Windows-Einstellungen. Sie können unabhängig voneinander eine von 11 Sprachen und ein helles oder dunkles Design wählen. Die App speichert Ihre Auswahl. Bei einer nicht unterstützten Windows-Sprache wird Englisch verwendet.

## Erstellen und testen

Installieren Sie unter Windows das .NET 10 SDK und die Windows App SDK-Entwicklungstools für WinUI 3. Führen Sie die folgenden Befehle in PowerShell im Stammverzeichnis des Repositorys aus.

```powershell
dotnet build PDFCombiner.csproj -p:Platform=x64
dotnet test PdfCombinerUnitTests
```

---

[MIT-Lizenz](../LICENSE) · [Hinweise zu Drittanbietern](../ThirdPartyNotices.txt)
