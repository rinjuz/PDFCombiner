# PDFCombiner

[English](../README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · **Português** · [Українська](README.uk.md) · [简体中文](README.zh.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

O PDFCombiner é um **aplicativo gratuito para Windows** que reúne PDFs e imagens em um único PDF. Escolha as páginas que você precisa, organize-as na ordem desejada e salve o resultado.

**Seus arquivos ficam no seu computador.** O PDFCombiner converte e combina os arquivos localmente, sem enviá-los a um servidor. O aplicativo **não limita o tamanho dos arquivos**. Documentos grandes podem exigir mais memória RAM e espaço livre em disco.

![PDFCombiner — Seleção de páginas de três PDFs](screenshots/pt.png)

**Formatos compatíveis** · PDF, DOCX, DOC, RTF, XLS, XLSX, PPT, PPTX, JPEG (JPG, JFIF), PNG, BMP, GIF (apenas o primeiro quadro), TIFF de várias páginas.

Quando instalado, o Microsoft Word exporta DOC, DOCX e RTF diretamente para PDF, preservando o layout. Sem o Word, DOCX e RTF usam formatação simplificada. DOC requer o Word.

Se o Word estiver lento, desmarque **Usar o Microsoft Word para arquivos RTF** nas configurações. Os arquivos RTF da lista serão recarregados com formatação simplificada.

XLS e XLSX exigem o Microsoft Excel. As áreas de impressão e a configuração de página de cada planilha são preservadas.

PPT e PPTX exigem o Microsoft PowerPoint. O PDF preserva o tamanho e o layout dos slides.

## Como criar um PDF

1. Arraste os arquivos para a janela ou clique em **Adicionar arquivos**.
2. Arraste as linhas para reordenar os arquivos.
3. Deixe **Páginas a incluir** em branco para incluir todas. Digite `1, 3-5` para incluir as páginas 1, 3, 4 e 5. Use intervalos crescentes e evite repetir páginas na mesma linha.
4. Clique em **Criar PDF…** e escolha um novo nome de arquivo. Clique em **Abrir** para conferir o resultado.

## Idioma e tema

Clique na engrenagem ao lado de **Combinar PDFs**. Por padrão, as duas opções seguem o Windows. Você pode escolher separadamente um dos 11 idiomas e o tema claro ou escuro. O aplicativo salva suas preferências. Se o idioma do Windows não estiver disponível, o aplicativo usa o inglês.

## Compilação e testes

No Windows, instale o SDK do .NET 10 e as ferramentas de desenvolvimento do Windows App SDK para WinUI 3. Execute estes comandos no PowerShell a partir da raiz do repositório.

```powershell
dotnet build PDFCombiner.csproj -p:Platform=x64
dotnet test PdfCombinerUnitTests
```

---

[Licença MIT](../LICENSE) · [Avisos de terceiros](../ThirdPartyNotices.txt)
