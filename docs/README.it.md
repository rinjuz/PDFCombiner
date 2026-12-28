# PDFCombiner

[English](../README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · **Italiano** · [Português](README.pt.md) · [Українська](README.uk.md) · [简体中文](README.zh.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

PDFCombiner è un’**app gratuita per Windows** che unisce PDF e immagini in un unico PDF. Scegli le pagine che ti servono, mettile in ordine e salva il risultato.

**I file restano sul tuo computer.** PDFCombiner li converte e li unisce in locale, senza caricarli su un server. L’app **non impone limiti alle dimensioni dei file**. I documenti di grandi dimensioni possono richiedere più memoria RAM e spazio libero su disco.

![PDFCombiner — Selezione di pagine da tre PDF](screenshots/it.png)

**Formati supportati** · PDF, DOCX, DOC, RTF, XLS, XLSX, PPT, PPTX, JPEG (JPG, JFIF), PNG, BMP, GIF (solo il primo fotogramma), TIFF multipagina.

Se Microsoft Word è installato, esporta direttamente DOC, DOCX e RTF in PDF mantenendo la struttura delle pagine. Senza Word, DOCX e RTF usano una formattazione semplificata. DOC richiede Word.

Se Word è lento, disattiva **Usa Microsoft Word per i file RTF** nelle impostazioni. I file RTF in elenco verranno ricaricati con una formattazione semplificata.

XLS e XLSX richiedono Microsoft Excel. Vengono mantenute le aree di stampa e le impostazioni di pagina di ogni foglio.

PPT e PPTX richiedono Microsoft PowerPoint. Il PDF conserva le dimensioni e il layout delle diapositive.

## Creare un PDF

1. Trascina i file nella finestra o fai clic su **Aggiungi file**.
2. Trascina le righe per riordinare i file.
3. Lascia vuoto il campo **Pagine da includere** per includerle tutte. Inserisci `1, 3-5` per includere le pagine 1, 3, 4 e 5. Usa intervalli crescenti ed evita di ripetere una pagina nella stessa riga.
4. Fai clic su **Crea PDF…** e scegli un nuovo nome per il file. Fai clic su **Apri** per controllare il risultato.

## Lingua e tema

Fai clic sull’ingranaggio accanto a **Unisci PDF**. Per impostazione predefinita entrambe le opzioni seguono Windows. Puoi scegliere separatamente una delle 11 lingue e il tema chiaro o scuro. L’app ricorda le preferenze. Se la lingua di Windows non è disponibile, viene usato l’inglese.

## Compilazione e test

Su Windows installa .NET 10 SDK e gli strumenti di sviluppo di Windows App SDK per WinUI 3. Esegui questi comandi in PowerShell dalla radice del repository.

```powershell
dotnet build PDFCombiner.csproj -p:Platform=x64
dotnet test PdfCombinerUnitTests
```

---

[Licenza MIT](../LICENSE) · [Avvisi di terze parti](../ThirdPartyNotices.txt)
