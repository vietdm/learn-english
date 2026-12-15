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

Write-Host "[LearnEnglish] Portable app ready at: $(Join-Path $OutDir 'LearnEnglish.exe')"
Write-Host "[LearnEnglish] Double-click LearnEnglish.cmd at project root to run."
