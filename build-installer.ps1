$ErrorActionPreference = "Stop"

$project = Join-Path $PSScriptRoot "SunWukongCursor.csproj"
$output = Join-Path $PSScriptRoot "publish"
$executable = Join-Path $output "SunWukongCursor.exe"
$installerScript = Join-Path $PSScriptRoot "installer.iss"

dotnet publish $project -c Release -r win-x64 --self-contained true -o $output
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
if (-not (Test-Path $executable)) { throw "Publish did not produce $executable" }

& (Join-Path $PSScriptRoot "test-windows.ps1") $executable
if ($LASTEXITCODE -ne 0) { throw "Windows UI smoke test failed with exit code $LASTEXITCODE" }

$iscc = Get-Command iscc.exe -ErrorAction SilentlyContinue
if ($null -eq $iscc) {
    $innoCandidates = @(
        (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
        (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe")
    )
    $isccPath = $innoCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($null -eq $isccPath) {
        throw "The Windows UI smoke test passed, but Inno Setup 6 was not found. Install it from https://jrsoftware.org/isinfo.php."
    }
    $isccPath = (Resolve-Path $isccPath).Path
} else {
    $isccPath = $iscc.Source
}

New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot "installer") | Out-Null
Push-Location $PSScriptRoot
try {
    & $isccPath "installer.iss"
} finally {
    Pop-Location
}
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed with exit code $LASTEXITCODE" }

$setup = Join-Path $PSScriptRoot "installer\NgoKhongCursor-Setup-x64.exe"
if (-not (Test-Path $setup)) { throw "Inno Setup did not produce $setup" }
Write-Host "Installer created: $setup"
