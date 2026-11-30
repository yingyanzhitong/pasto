param([Parameter(Mandatory)][string]$Installer)

$ErrorActionPreference = "Stop"
if (-not $IsWindows) { throw "安装与卸载验收需要独立 Windows 会话。" }
$Installer = (Resolve-Path $Installer).Path
$temporary = Join-Path $env:TEMP ("pasto-setup-test-" + [guid]::NewGuid().ToString("N"))
$installDirectory = Join-Path $temporary "Installed Pasto"
$historyDirectory = Join-Path $env:LOCALAPPDATA "Pasto/Windows"
$sentinel = Join-Path $historyDirectory ("setup-test-" + [guid]::NewGuid().ToString("N"))
$registry = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Pasto.Windows"
if (Test-Path $registry) { throw "测试会话已安装 Pasto，请使用独立会话。" }
$process = $null
$mcpProcess = $null

function Invoke-Setup([string]$Path, [string]$Arguments, [int]$Expected = 0) {
    $result = Start-Process -FilePath $Path -ArgumentList $Arguments -Wait -PassThru
    if ($result.ExitCode -ne $Expected) { throw "$Path 返回 $($result.ExitCode)，预期 $Expected" }
}

try {
    New-Item -ItemType Directory -Force $temporary, $historyDirectory | Out-Null
    Set-Content -Path $sentinel -Value "synthetic-history-marker"
    Invoke-Setup $Installer "/S /D=$installDirectory"
    if (-not (Test-Path "$installDirectory/Pasto.exe")) { throw "安装后缺少应用。" }
    if (-not (Test-Path "$installDirectory/coreclr.dll")) { throw "安装后缺少运行时。" }
    if (-not (Test-Path "$installDirectory/pasto-mcp.exe")) { throw "安装后缺少 MCP 服务。" }
    if (-not (Test-Path "$installDirectory/ocr/tesseract.exe")) { throw "安装后缺少图片文字识别程序。" }
    if ((Get-ItemProperty $registry).InstallLocation -ne $installDirectory) { throw "卸载注册目录不正确。" }
    $menu = Join-Path ([Environment]::GetFolderPath("Programs")) "Pasto/Pasto.lnk"
    if (-not (Test-Path $menu)) { throw "缺少开始菜单快捷方式。" }
    $uninstaller = Join-Path $installDirectory "Uninstall.exe"
    $process = Start-Process "$installDirectory/Pasto.exe" -ArgumentList "--data-dir `"$temporary/Data`"" -PassThru
    $startupTimeout = [System.Diagnostics.Stopwatch]::StartNew()
    while (-not $process.HasExited -and $startupTimeout.Elapsed.TotalSeconds -lt 12 -and
            -not (Test-Path "$temporary/Data/history.db")) {
        Start-Sleep -Milliseconds 200
    }
    if ($process.HasExited) { throw "安装后的应用未能常驻。" }
    if (-not (Test-Path "$temporary/Data/history.db")) { throw "应用未初始化隔离数据库。" }
    Invoke-Setup $Installer "/S" 1
    Invoke-Setup $uninstaller "/S _?=$installDirectory" 1
    if ($process.HasExited) { throw "安装保护不应终止运行中的应用。" }
    # Only stop the synthetic-data process created by this test.
    Stop-Process -Id $process.Id -Force
    $process.WaitForExit()
    $mcp = New-Object System.Diagnostics.ProcessStartInfo
    $mcp.FileName = Join-Path $installDirectory "pasto-mcp.exe"
    $mcp.Arguments = '--data-dir "' + (Join-Path $temporary "McpData") + '"'
    $mcp.UseShellExecute = $false
    $mcp.CreateNoWindow = $true
    $mcp.RedirectStandardInput = $true
    $mcp.RedirectStandardOutput = $true
    $mcpProcess = [System.Diagnostics.Process]::Start($mcp)
    $mcpProcess.StandardInput.WriteLine('{"jsonrpc":"2.0","id":4,"method":"initialize","params":{"protocolVersion":"2025-11-25","capabilities":{},"clientInfo":{"name":"Installer smoke","version":"1"}}}')
    $mcpProcess.StandardInput.Flush()
    $handshake = $mcpProcess.StandardOutput.ReadLineAsync()
    if (-not $handshake.Wait(5000) -or ($handshake.Result | ConvertFrom-Json).result.protocolVersion -ne "2025-11-25") {
        throw "安装后的 MCP 服务握手失败。"
    }
    function Invoke-McpTool([int]$Id, [string]$Name, [hashtable]$Arguments) {
        $request = @{ jsonrpc = "2.0"; id = $Id; method = "tools/call"; params = @{ name = $Name; arguments = $Arguments } }
        $mcpProcess.StandardInput.WriteLine(($request | ConvertTo-Json -Depth 6 -Compress))
        $mcpProcess.StandardInput.Flush()
        $reply = $mcpProcess.StandardOutput.ReadLineAsync()
        if (-not $reply.Wait(5000)) { throw "安装后的 MCP 工具无响应。" }
        $response = $reply.Result | ConvertFrom-Json
        if ($response.id -ne $Id -or $response.error -or $response.result.isError) { throw "安装后的 MCP 工具返回失败。" }
        return $response.result
    }
    $sample = "Windows installed MCP synthetic test content"
    $created = Invoke-McpTool 5 "create_item" @{ content = $sample }
    $found = Invoke-McpTool 6 "search" @{ query = "MCP synthetic" }
    $read = Invoke-McpTool 7 "read_item" @{ id = $created.structuredContent.id }
    if ($found.structuredContent.items[0].id -ne $created.structuredContent.id -or $read.content[0].text -ne $sample) {
        throw "安装后的 MCP 保存、搜索或读取结果不正确。"
    }
    Invoke-Setup $uninstaller "/S _?=$installDirectory" 1
    $mcpProcess.StandardInput.Close()
    if (-not $mcpProcess.WaitForExit(5000) -or $mcpProcess.ExitCode -ne 0) { throw "MCP 未能正常退出。" }
    Set-Content "$installDirectory/user-note.txt" "preserve unowned files"
    Invoke-Setup $uninstaller "/S"
    if (Test-Path "$installDirectory/Pasto.exe") { throw "卸载后应用仍存在。" }
    if (Test-Path "$installDirectory/coreclr.dll") { throw "卸载后运行时仍存在。" }
    if (Test-Path "$installDirectory/pasto-mcp.exe") { throw "卸载后 MCP 服务仍存在。" }
    if (Test-Path "$installDirectory/ocr/tesseract.exe") { throw "卸载后图片文字识别程序仍存在。" }
    if (Test-Path $registry) { throw "卸载注册信息未清理。" }
    if (Test-Path $menu) { throw "开始菜单未清理。" }
    if (-not (Test-Path "$installDirectory/user-note.txt")) { throw "卸载误删了非程序文件。" }
    if ((Get-Content $sentinel) -ne "synthetic-history-marker") { throw "卸载修改了历史目录。" }
    Write-Host "安装、启动、MCP 握手与数据读写、运行保护、卸载及历史保留检查通过。"
}
finally {
    if ($process -and -not $process.HasExited) { Stop-Process -Id $process.Id -Force; $process.WaitForExit() }
    if ($mcpProcess -and -not $mcpProcess.HasExited) { Stop-Process -Id $mcpProcess.Id -Force; $mcpProcess.WaitForExit() }
    if (Test-Path $sentinel) { Remove-Item $sentinel }
    # On failures retain installation files so the runner can inspect them.
    if (-not (Test-Path $registry)) { Remove-Item $temporary -Recurse -Force -ErrorAction SilentlyContinue }
}
