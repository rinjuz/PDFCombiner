$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$stage = Join-Path $root "bin\portable-$([guid]::NewGuid())"
$app = Join-Path $stage 'PDFCombiner'
$dist = Join-Path $PSScriptRoot 'dist'

try {
    dotnet publish "$root\PDFCombiner.csproj" -c Release -p:Platform=x64 -p:PublishProfile=FolderProfile --self-contained true -o $app
    if ($LASTEXITCODE -ne 0) { throw 'PDFCombiner publish failed.' }

    Get-ChildItem -LiteralPath $app -Recurse -File -Filter '*.pdb' | Remove-Item
    Copy-Item -LiteralPath "$root\LICENSE" -Destination $app
    New-Item -ItemType File -Path "$app\portable.flag" | Out-Null

    $version = [System.Version](Get-Item "$app\PDFCombiner.exe").VersionInfo.FileVersion
    $name = "PDFCombiner-$($version.ToString(3))-win-x64-Portable.zip"
    New-Item -ItemType Directory -Force -Path $dist | Out-Null
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($app, "$stage\$name",
        [System.IO.Compression.CompressionLevel]::Optimal, $true)
    Move-Item -LiteralPath "$stage\$name" -Destination "$dist\$name" -Force
    Get-Item -LiteralPath "$dist\$name"
}
finally {
    if (Test-Path -LiteralPath $stage) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
