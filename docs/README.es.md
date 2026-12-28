# PDFCombiner

[English](../README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · **Español** · [Italiano](README.it.md) · [Português](README.pt.md) · [Українська](README.uk.md) · [简体中文](README.zh.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

PDFCombiner es una **aplicación gratuita para Windows** que combina archivos PDF e imágenes en un solo PDF. Elige las páginas que necesitas, ordénalas y guarda el resultado.

**Tus archivos permanecen en tu equipo.** PDFCombiner los convierte y combina de forma local, sin subirlos a ningún servidor. La aplicación **no limita el tamaño de los archivos**. Los documentos grandes pueden requerir más memoria RAM y espacio libre en disco.

![PDFCombiner — Selección de páginas de tres PDF](screenshots/es.png)

**Formatos compatibles** · PDF, DOCX, DOC, RTF, XLS, XLSX, PPT, PPTX, JPEG (JPG, JFIF), PNG, BMP, GIF (solo el primer fotograma), TIFF multipágina.

Si Microsoft Word está instalado, exporta DOC, DOCX y RTF directamente a PDF conservando el diseño. Sin Word, se aplica un formato simplificado a DOCX y RTF. DOC requiere Word.

Si Word tarda en procesar RTF, desactiva **Usar Microsoft Word para archivos RTF** en la configuración. Los archivos RTF de la lista se volverán a cargar con formato simplificado.

XLS y XLSX requieren Microsoft Excel. Se respetan las áreas de impresión y la configuración de página de cada hoja.

PPT y PPTX requieren Microsoft PowerPoint. El PDF conserva el tamaño y el diseño de las diapositivas.

## Crear un PDF

1. Arrastra los archivos a la ventana o pulsa **Añadir archivos**.
2. Arrastra las filas para ordenar los archivos.
3. Deja **Páginas a incluir** en blanco para incluirlas todas. Escribe `1, 3-5` para incluir las páginas 1, 3, 4 y 5. Usa intervalos ascendentes y evita repetir páginas en una misma fila.
4. Pulsa **Crear PDF…** y elige un nombre de archivo nuevo. Pulsa **Abrir** para revisar el resultado.

## Idioma y tema

Pulsa el engranaje junto a **Combinar PDF**. Ambos ajustes siguen la configuración de Windows de forma predeterminada. Puedes elegir por separado uno de los 11 idiomas y el tema claro u oscuro. La aplicación recuerda tus preferencias. Si el idioma de Windows no está disponible, se usa el inglés.

## Compilación y pruebas

En Windows, instala el SDK de .NET 10 y las herramientas de desarrollo de Windows App SDK para WinUI 3. Ejecuta estos comandos en PowerShell desde la raíz del repositorio.

```powershell
dotnet build PDFCombiner.csproj -p:Platform=x64
dotnet test PdfCombinerUnitTests
```

---

[Licencia MIT](../LICENSE) · [Avisos de terceros](../ThirdPartyNotices.txt)
