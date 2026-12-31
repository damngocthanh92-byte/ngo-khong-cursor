$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "SunWukongCursor.csproj"
$output = Join-Path $PSScriptRoot "publish"

dotnet publish $project -c Release -r win-x64 --self-contained true -o $output
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}
& (Join-Path $PSScriptRoot "test-windows.ps1") (Join-Path $output "SunWukongCursor.exe")
Write-Host "Published Windows x64 application to $output"
