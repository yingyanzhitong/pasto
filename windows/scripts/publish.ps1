param(
    [string]$Output = (Join-Path $PSScriptRoot "../dist/win-x64"),
    [switch]$SkipTests,
    [switch]$DirectoryOnly
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path $PSScriptRoot -Parent

function Invoke-DotNet {
    param([string[]]$Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet 命令失败，退出码 $LASTEXITCODE" }
}

Push-Location $projectRoot
$mcpOutput = [System.IO.Directory]::CreateTempSubdirectory("pasto-mcp-").FullName
$translationOutput = [System.IO.Directory]::CreateTempSubdirectory("pasto-translation-").FullName
try {
    if (-not $SkipTests) {
        Invoke-DotNet -Arguments @("restore", "tests/Pasto.Core.Tests/Pasto.Core.Tests.csproj", "--locked-mode")
        Invoke-DotNet -Arguments @("run", "--project", "tests/Pasto.Core.Tests", "-c", "Release", "--no-restore")
    }
    Invoke-DotNet -Arguments @("restore", "src/Pasto.Windows/Pasto.Windows.csproj", "--locked-mode", "-p:SelfContained=true")
    Invoke-DotNet -Arguments @(
        "publish", "src/Pasto.Windows/Pasto.Windows.csproj", "-c", "Release",
        "--self-contained", "true", "--no-restore", "-o", $Output
    )
    Invoke-DotNet -Arguments @(
        "publish", "src/Pasto.Mcp/Pasto.Mcp.csproj", "-c", "Release", "-p:PastoWindowsPublish=true",
        "--self-contained", "true", "-p:RestoreLockedMode=true", "-o", $mcpOutput
    )
    foreach ($name in @("pasto-mcp.exe", "pasto-mcp.dll", "pasto-mcp.deps.json", "pasto-mcp.runtimeconfig.json")) {
        Copy-Item (Join-Path $mcpOutput $name) $Output
    }
    if (-not (Test-Path (Join-Path $Output "Pasto.exe"))) { throw "发布目录缺少 Pasto.exe。" }
    if (-not (Test-Path (Join-Path $Output "e_sqlite3.dll"))) { throw "发布目录缺少 SQLite x64 依赖。" }
    $python = Get-Command python -ErrorAction SilentlyContinue
    if (-not $python) { $python = Get-Command python3 -ErrorAction Stop }
    & $python.Source (Join-Path $PSScriptRoot "prepare_ocr.py") $Output
    if ($LASTEXITCODE -ne 0) { throw "Windows OCR 组件构建失败，退出码 $LASTEXITCODE" }
    $translationStage = Join-Path $translationOutput "translation"
    & $python.Source (Join-Path $PSScriptRoot "prepare-local-translation.py") $translationStage
    if ($LASTEXITCODE -ne 0) { throw "Windows 离线翻译组件构建失败，退出码 $LASTEXITCODE" }
    $translationTarget = Join-Path $Output "translation"
    if (Test-Path -LiteralPath $translationTarget) { Remove-Item -LiteralPath $translationTarget -Recurse -Force }
    Move-Item -LiteralPath $translationStage -Destination $translationTarget
    Write-Host "Windows x64 自包含产物已生成到 $Output"
    if (-not $DirectoryOnly) {
        & $python.Source (Join-Path $PSScriptRoot "build-installer.py") --payload $Output --output-dir (Split-Path $Output -Parent)
        if ($LASTEXITCODE -ne 0) { throw "Windows 安装程序构建失败，退出码 $LASTEXITCODE" }
    }
}
finally {
    Remove-Item $translationOutput -Recurse -Force
    Remove-Item $mcpOutput -Recurse -Force
    Pop-Location
}
