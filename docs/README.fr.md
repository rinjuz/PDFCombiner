# PDFCombiner

[English](../README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · **Français** · [Español](README.es.md) · [Italiano](README.it.md) · [Português](README.pt.md) · [Українська](README.uk.md) · [简体中文](README.zh.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

PDFCombiner est une **application gratuite pour Windows** qui réunit des PDF et des images dans un seul PDF. Sélectionnez les pages souhaitées, mettez-les dans l’ordre et enregistrez le résultat.

**Vos fichiers restent sur votre ordinateur.** PDFCombiner les convertit et les fusionne localement, sans les envoyer à un serveur. L’application **n’impose aucune limite de taille aux fichiers**. Les documents volumineux peuvent nécessiter davantage de mémoire vive et d’espace disque disponible.

![PDFCombiner — Sélection de pages dans trois PDF](screenshots/fr.png)

**Formats pris en charge** · PDF, DOCX, DOC, RTF, XLS, XLSX, PPT, PPTX, JPEG (JPG, JFIF), PNG, BMP, GIF (première image uniquement), TIFF multipage.

Si Microsoft Word est installé, il exporte directement les fichiers DOC, DOCX et RTF en PDF en conservant la mise en page. Sans Word, la mise en forme des fichiers DOCX et RTF est simplifiée. Le format DOC nécessite Word.

Si Word est lent, décochez **Utiliser Microsoft Word pour les fichiers RTF** dans les paramètres. Les fichiers RTF de la liste seront rechargés avec une mise en forme simplifiée.

XLS et XLSX nécessitent Microsoft Excel. Les zones d'impression et la mise en page de chaque feuille sont conservées.

Les fichiers PPT et PPTX nécessitent Microsoft PowerPoint. La taille et la mise en page des diapositives sont conservées dans le PDF.

## Créer un PDF

1. Déposez les fichiers dans la fenêtre ou cliquez sur **Ajouter des fichiers**.
2. Faites glisser les lignes pour modifier l’ordre des fichiers.
3. Laissez **Pages à inclure** vide pour conserver toutes les pages. Saisissez `1, 3-5` pour inclure les pages 1, 3, 4 et 5. Indiquez les plages dans l’ordre croissant et évitez les doublons sur une même ligne.
4. Cliquez sur **Créer le PDF…** et choisissez un nouveau nom de fichier. Cliquez sur **Ouvrir** pour vérifier le résultat.

## Langue et thème

Cliquez sur la roue dentée à côté de **Fusionner des PDF**. Les deux réglages suivent Windows par défaut. Vous pouvez choisir séparément une des 11 langues et un thème clair ou sombre. L’application mémorise vos choix. Si la langue de Windows est indisponible, l’anglais est utilisé.

## Compilation et tests

Sous Windows, installez le SDK .NET 10 et les outils de développement du SDK d’application Windows pour WinUI 3. Dans PowerShell, exécutez ces commandes à la racine du dépôt.

```powershell
dotnet build PDFCombiner.csproj -p:Platform=x64
dotnet test PdfCombinerUnitTests
```

---

[Licence MIT](../LICENSE) · [Mentions relatives aux composants tiers](../ThirdPartyNotices.txt)
