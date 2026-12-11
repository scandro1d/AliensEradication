# Builds dist\Builder.exe.
# Requires a compiled GZDoom in ..\gzdoom-master\build\Release (or pass -EngineDir).
param([string]$EngineDir = "$PSScriptRoot\..\gzdoom-master\build\Release")
$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$obj = "$PSScriptRoot\obj"; $dist = "$PSScriptRoot\dist"
New-Item -ItemType Directory -Force $obj, $dist | Out-Null

if (-not (Test-Path "$EngineDir\gzdoom.exe")) { throw "gzdoom.exe not found in $EngineDir" }

# 1. Pack the engine (everything except debug/link leftovers).
$engineZip = "$obj\engine.zip"
if (Test-Path $engineZip) { Remove-Item $engineZip }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$root = (Resolve-Path $EngineDir).Path.TrimEnd('\')
$zip = [System.IO.Compression.ZipFile]::Open($engineZip, 'Create')
try {
  Get-ChildItem $root -Recurse -File | Where-Object { $_.Extension -notin '.pdb', '.lib', '.exp', '.ilk', '.ini' } | ForEach-Object {
    $rel = $_.FullName.Substring($root.Length + 1).Replace('\', '/')
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $rel, 'Optimal') | Out-Null
  }
  # Runtime DLLs GZDoom loads dynamically and the source build doesn't produce:
  # openal32.dll (OpenAL Soft, sound output) and libsndfile-1.dll (WAV/OGG/FLAC decoding).
  foreach ($dll in 'openal32.dll', 'libsndfile-1.dll') {
    $src = "$PSScriptRoot\engine-extra\$dll"
    if (-not (Test-Path $src)) { throw "Missing $src - sound would not work" }
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $src, $dll, 'Optimal') | Out-Null
  }
} finally { $zip.Dispose() }

# 2. Launcher stub (aliens icon) -> embedded into the builder.
& $csc /nologo /target:winexe /optimize+ /platform:anycpu "/win32icon:$PSScriptRoot\assets\aliens.ico" `
  "/out:$obj\stub.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll "$PSScriptRoot\src\Stub.cs"
if ($LASTEXITCODE) { throw "stub compile failed" }

# 3. Builder (builder icon) with stub + engine embedded.
& $csc /nologo /target:winexe /optimize+ /platform:anycpu "/win32icon:$PSScriptRoot\assets\builder.ico" `
  "/out:$dist\Builder.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
  "/resource:$obj\stub.exe,stub.exe" "/resource:$engineZip,engine.zip" "$PSScriptRoot\src\Builder.cs"
if ($LASTEXITCODE) { throw "builder compile failed" }
Copy-Item "$PSScriptRoot\assets\builder.png", "$PSScriptRoot\assets\aliens.png" $dist
Write-Host "Built $dist\Builder.exe"
