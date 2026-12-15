param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root "artifacts\publish"

# Inno Setup 6 を優先し、無ければ 7、最後に PATH 上の ISCC.exe を使う
$isccCandidates = foreach ($ver in 6, 7) {
    foreach ($base in "$env:LOCALAPPDATA\Programs", ${env:ProgramFiles(x86)}, $env:ProgramFiles) {
        if ($base) { Join-Path $base "Inno Setup $ver\ISCC.exe" }
    }
}
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { $iscc = (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source }
if (-not $iscc) { throw "Inno Setup が見つかりません。winget install JRSoftware.InnoSetup" }

if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
dotnet publish (Join-Path $root "src\BtKeyboardIndicator\BtKeyboardIndicator.csproj") `
    -c Release -r win-x64 --self-contained false -o $publishDir "-p:Version=$Version"
if ($LASTEXITCODE -ne 0) { throw "dotnet publish に失敗しました" }

& $iscc "/DAppVersion=$Version" "/DPublishDir=$publishDir" (Join-Path $PSScriptRoot "BtKeyboardIndicator.iss")
if ($LASTEXITCODE -ne 0) { throw "ISCC に失敗しました" }
