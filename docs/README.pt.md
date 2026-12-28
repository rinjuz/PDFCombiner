# PDFCombiner

[English](../README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · **Português** · [Українська](README.uk.md) · [简体中文](README.zh.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Combine PDFs e imagens em um único PDF no Windows. Escolha as páginas de cada arquivo e a ordem em que aparecem. Todo o processamento é feito no seu computador.

![PDFCombiner — Seleção de páginas de três PDFs](screenshots/pt.png)

**Formatos compatíveis** · PDF, JPEG (JPG, JFIF), PNG, BMP, GIF (apenas o primeiro quadro), TIFF de várias páginas.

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
