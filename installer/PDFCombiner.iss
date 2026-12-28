#define AppVersion "1.0.0"
#define Project ".."
#define AppExe "PDFCombiner.exe"

[Setup]
AppId=rinjuz.PDFCombiner.x64
AppName=PDFCombiner
AppVersion={#AppVersion}
AppPublisher=rinjuz
AppPublisherURL=https://github.com/rinjuz/PDFCombiner
DefaultDirName={localappdata}\Programs\PDFCombiner
DefaultGroupName=PDFCombiner
UsePreviousGroup=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
SetupIconFile={#Project}\Assets\Combiner\AppIcon.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=dist
OutputBaseFilename=PDFCombiner-{#AppVersion}-win-x64-Setup
Compression=lzma2
SolidCompression=yes
ShowLanguageDialog=yes
LanguageDetectionMethod=uilanguage

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "ukrainian"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[Files]
Source: "{#Project}\Publish\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Project}\Publish\*"; Excludes: "{#AppExe},*.pdb"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Project}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\PDFCombiner"; Filename: "{app}\{#AppExe}"

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,PDFCombiner}"; Flags: nowait postinstall skipifsilent
