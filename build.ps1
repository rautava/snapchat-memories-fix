# Build script for SnapFix
# Creates a self-contained single-file executable for Windows

param(
    [switch]$Debug,
    [switch]$Clean
)

$ProjectPath = ".\SnapFix"
$OutputMessage = "Building SnapFix executable..."

if ($Clean) {
    Write-Host "Cleaning previous builds..." -ForegroundColor Yellow
    Remove-Item "$ProjectPath\bin" -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item "$ProjectPath\obj" -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host $OutputMessage -ForegroundColor Cyan

$Config = if ($Debug) { "Debug" } else { "Release" }

dotnet publish "$ProjectPath" `
    -c $Config `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:PublishTrimmed=true

if ($LASTEXITCODE -eq 0) {
    Write-Host "`nBuild successful!" -ForegroundColor Green
    $ExePath = "$ProjectPath\bin\$Config\net10.0\win-x64\publish\SnapFix.exe"

    if (Test-Path $ExePath) {
        $Size = [math]::Round((Get-Item $ExePath).Length / 1MB, 2)
        Write-Host "Executable location: $ExePath" -ForegroundColor Green
        Write-Host "Executable size: $Size MB" -ForegroundColor Green
    }
} else {
    Write-Host "`nBuild failed!" -ForegroundColor Red
    exit 1
}
