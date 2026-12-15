$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$Csproj = Join-Path $ProjectRoot "src\LearnEnglish.App\LearnEnglish.App.csproj"
$OutDir = Join-Path $ProjectRoot "app"

Write-Host "[LearnEnglish] Publishing portable Windows app (non-single-file, zero %TEMP% extraction) -> $OutDir"
dotnet publish $Csproj `
  -c Release `
  -o $OutDir `
  --no-restore `
  --no-self-contained `
  -p:PublishSingleFile=false `
  -m:1 `
  --disable-build-servers

if ($LASTEXITCODE -ne 0) {
  exit $LASTEXITCODE
}

$ExePath = Join-Path $OutDir "LearnEnglish.exe"
$IconPath = Join-Path $OutDir "Assets\app.ico"
$ShortcutPath = Join-Path $ProjectRoot "LearnEnglish.lnk"

$WshShell = New-Object -ComObject WScript.Shell
$Shortcut = $WshShell.CreateShortcut($ShortcutPath)
$Shortcut.TargetPath = $ExePath
$Shortcut.WorkingDirectory = $OutDir
if (Test-Path $IconPath) {
  $Shortcut.IconLocation = "$IconPath,0"
}
$Shortcut.Description = "LearnEnglish - Hoc tu vung & phat am IPA"
$Shortcut.Save()

Write-Host "[LearnEnglish] Portable app ready at: $ExePath"
Write-Host "[LearnEnglish] Root shortcut created at: $ShortcutPath"
