# PDFCombiner

[English](../README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português](README.pt.md) · [Українська](README.uk.md) · [简体中文](README.zh.md) · [日本語](README.ja.md) · **한국어**

PDFCombiner는 여러 PDF와 이미지를 하나의 PDF로 합치는 **무료 Windows 앱**입니다. 필요한 페이지를 선택하고 원하는 순서로 정렬한 뒤 저장하세요.

**파일은 사용자 컴퓨터에 그대로 남습니다.** PDFCombiner는 파일을 서버에 전송하지 않고 컴퓨터에서 직접 변환하고 병합합니다. 앱 자체에는 **파일 크기 제한이 없습니다**. 큰 문서를 처리할 때는 메모리와 디스크 여유 공간이 더 필요할 수 있습니다.

![PDFCombiner — PDF 세 개에서 페이지 선택](screenshots/ko.png)

**지원 형식** · PDF, DOCX, DOC, RTF, XLS, XLSX, PPT, PPTX, JPEG (JPG, JFIF), PNG, BMP, GIF (첫 프레임만 사용), 여러 페이지로 된 TIFF.

모든 옵션은 기본적으로 꺼져 있습니다. DOC/DOCX, XLS/XLSX, PPT/PPTX, RTF별로 .NET 빠른 내보내기를 켤 수 있습니다. 레이아웃이 크게 달라질 수 있습니다. 이전 형식의 파일은 Office에서 먼저 새 형식의 임시 복사본으로 저장합니다. 로딩 중에 현재 파일을 건너뛰거나 대기열을 중단할 수 있습니다.

## PDF 만들기

1. 파일을 창에 끌어다 놓거나 **파일 추가** 버튼을 클릭하세요.
2. 행을 끌어 파일 순서를 변경하세요.
3. 모든 페이지를 포함하려면 **포함할 페이지** 칸을 비워 두세요. `1, 3-5` 를 입력하면 1, 3, 4, 5페이지가 포함됩니다. 범위는 오름차순으로 입력하고 한 행에서 같은 페이지를 중복 지정하지 마세요.
4. **PDF 만들기…** 버튼을 클릭하고 새 파일 이름을 지정하세요. **열기** 버튼을 클릭해 결과를 확인하세요.

## 언어 및 테마

**PDF 병합** 옆의 톱니바퀴를 클릭하세요. 기본적으로 두 설정 모두 Windows 설정을 따릅니다. 11개 언어 중 하나와 라이트 또는 다크 테마를 각각 선택할 수 있습니다. 선택한 설정은 저장됩니다. Windows 표시 언어를 지원하지 않으면 영어가 사용됩니다.

## 빌드 및 테스트

Windows에 .NET 10 SDK와 WinUI 3용 Windows App SDK 개발 도구를 설치하세요. 저장소 루트에서 PowerShell을 열고 다음 명령을 실행하세요.

```powershell
dotnet build PDFCombiner.csproj -p:Platform=x64
dotnet test PdfCombinerUnitTests
```

---

[MIT 라이선스](../LICENSE) · [타사 고지 사항](../ThirdPartyNotices.txt)
