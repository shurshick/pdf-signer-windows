param(
  [Parameter(Mandatory = $true)]
  [string] $ArtifactsDir,

  [Parameter(Mandatory = $true)]
  [string] $Version
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$portable = Join-Path $ArtifactsDir "pdf-signer-windows-$Version-portable.zip"
$setup = Join-Path $ArtifactsDir "pdf-signer-windows-$Version-setup.exe"
$sums = Join-Path $ArtifactsDir 'SHA256SUMS.txt'

if (!(Test-Path $portable)) { throw "Missing portable ZIP: $portable" }
if (!(Test-Path $setup)) { throw "Missing setup EXE: $setup" }
if (!(Test-Path $sums)) { throw "Missing SHA256SUMS.txt: $sums" }

$entries = [System.IO.Compression.ZipFile]::OpenRead($portable)
try {
  $names = @($entries.Entries | ForEach-Object { $_.FullName })
  foreach ($required in @('PdfSignerWindows.exe', 'PdfSignerWindows.exe.config', 'itextsharp.dll', 'BouncyCastle.Cryptography.dll')) {
    if ($names -notcontains $required) { throw "Portable ZIP is missing $required" }
  }

}
finally {
  $entries.Dispose()
}

$hashLines = Get-Content -Path $sums
foreach ($name in @((Split-Path $portable -Leaf), (Split-Path $setup -Leaf))) {
  $hash = (Get-FileHash -LiteralPath (Join-Path $ArtifactsDir $name) -Algorithm SHA256).Hash
  if ($hashLines -notcontains "$hash  $name") {
    throw "Invalid or missing SHA-256 for $name"
  }
}

Write-Host 'Release artifact verification passed.'
