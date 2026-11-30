param(
    [ValidateSet('setup','baseline')][string]$Package='setup',
    [switch]$PrimaryOnly,
    [switch]$Priority,
    [ValidateNotNullOrEmpty()][string[]]$Case
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
if ($PSVersionTable.PSEdition -eq 'Desktop') { $IsWindows = $true }
if (-not $IsWindows) { throw 'This script needs an isolated Windows desktop.' }

$priorityCases=@('primary-group-name','primary-group-keys','primary-tab-shades','primary-motion','primary-native-paste','preview-translation','preview-spelling','preview-spelling-panel','preview-spelling-language','group-wheel','group-wheel-handoff','paste-captured-release','capture-page-changes','shell-appearance-pair','panel-instant-toggle','settings-shortcut-recording','suggestion-handoff','group-page-switch','rich-card-style','saved-link-artwork','source-icon-rebind','settings-exclusion-save', 'paste-superseded-focus','paste-dismiss-escape','paste-dismiss-toggle','panel-native-backdrop','global-hotkey-priority')
if (($Priority -or $Case) -and $Package -ne 'setup') { throw 'Selected desktop cases require the candidate installer.' }
if ($Case) {
    $commands = $MyInvocation.MyCommand.ScriptBlock.Ast.FindAll({
        param($node)
        $node -is [System.Management.Automation.Language.CommandAst] -and $node.GetCommandName() -eq 'Test-PrimaryEvidence'
    }, $true)
    $knownCases = @($commands | ForEach-Object { $_.CommandElements[1].Value })
    $unknownCases = @($Case | Where-Object { $_ -notin $knownCases })
    if ($unknownCases.Count -gt 0) { throw "Unknown desktop QA case: $($unknownCases -join ', ')" }
}
$selectedCases = @(if ($Case) { $Case } elseif ($Priority) { $priorityCases })
$base = $PSScriptRoot
$installer = Join-Path $base ($Package + '.exe')
$manifest = Get-Content -LiteralPath (Join-Path $base 'qa-manifest.json') -Raw | ConvertFrom-Json
$expectedSetup = $manifest.sha256.PSObject.Properties[$Package + '.exe']
if (-not $expectedSetup -or (Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash -ne $expectedSetup.Value) {
    throw 'The installer does not match the QA media manifest.'
}

$root = Join-Path $env:TEMP 'Pasto-QA-Managed'
$owner = Join-Path $root '.pasto-qa-work'
$work = Join-Path $root 'work'
$install = Join-Path $work 'installed'
$results = Join-Path $work 'results'
$latest = Join-Path $root 'Pasto-QA-latest.zip'
$registry = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Pasto.Windows'
$mutex = [System.Threading.Mutex]::new($false, 'Local\Pasto.Windows.DesktopQA')
$held = $false
$published = $false
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
$oldScreenshots = $env:PASTO_SCREENSHOT_DIR
$oldOcr = $env:PASTO_REQUIRE_OCR
$checks = [ordered]@{}

try {
    try { $held = $mutex.WaitOne(0) }
    catch [System.Threading.AbandonedMutexException] { $held = $true }
    if (-not $held) { throw 'Another Pasto desktop QA run is active.' }
    if (Test-Path $registry) { throw 'An installation is still registered. Uninstall it in this test session before retrying.' }
    foreach ($path in @($root, $owner, $work, $latest)) {
        $item = Get-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        if ($item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Unexpected link in the QA workspace: $path"
        }
    }
    if (Test-Path -LiteralPath $root) {
        if (-not (Test-Path -LiteralPath $owner -PathType Leaf)) { throw "QA folder is already in use: $root" }
    } else {
        New-Item -Path $root -ItemType Directory | Out-Null
        New-Item -Path $owner -ItemType File | Out-Null
    }
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
    $drive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($root))
    if ($drive.AvailableFreeSpace -lt 2GB) { throw 'Desktop QA needs at least 2 GiB free on the test volume.' }
    New-Item -Path $results, (Join-Path $work 'tmp') -ItemType Directory -Force | Out-Null
    $env:TEMP = Join-Path $work 'tmp'
    $env:TMP = $env:TEMP
    $env:PASTO_SCREENSHOT_DIR = $results

    try {
        $os = Get-CimInstance Win32_OperatingSystem
        [ordered]@{ os=$os.Caption; version=$os.Version; build=$os.BuildNumber; nativeArch=$env:PROCESSOR_ARCHITECTURE; emulatedFrom=$env:PROCESSOR_ARCHITEW6432; package=$Package; selectedCases=$selectedCases } |
            ConvertTo-Json | Out-File "$results\environment.json" -Encoding utf8
        $expectedSetup.Value | Out-File "$results\installer.txt" -Encoding utf8
        & (Join-Path $base 'test-installer.ps1') -Installer $installer 6>&1 | Out-File "$results\installer.txt" -Append -Encoding utf8
        $checks['installer'] = 0
        $setup = Start-Process $installer -ArgumentList ('/S /D=' + $install) -Wait -PassThru
        if ($setup.ExitCode -ne 0) { throw "Installer exited with $($setup.ExitCode)" }
        if ($Package -eq 'setup') {
            $installedHashes = [ordered]@{}
            foreach ($entry in $manifest.installed.PSObject.Properties) {
                $path = Join-Path $install $entry.Name
                $installedHashes[$entry.Name] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
                if ($installedHashes[$entry.Name] -ne $entry.Value) { throw "Installed file does not match the candidate: $($entry.Name)" }
            }
            $installedHashes | ConvertTo-Json | Out-File "$results\candidate-files.json" -Encoding utf8
        }
        foreach ($name in @('Pasto.Windows.Tests.exe', 'Pasto.Windows.Tests.dll',
                'Pasto.Windows.Tests.deps.json', 'Pasto.Windows.Tests.runtimeconfig.json')) {
            $path = Join-Path $base $name
            if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $manifest.sha256.PSObject.Properties[$name].Value) {
                throw "Test file does not match the QA media manifest: $name"
            }
            Copy-Item -LiteralPath $path -Destination $install
        }
        if ($Package -eq 'setup') {
            # Run the test apphost with the same self-contained dependencies as the installed app.
            foreach ($manifestType in @('runtimeconfig.json', 'deps.json')) {
                Copy-Item -LiteralPath (Join-Path $install "Pasto.$manifestType") `
                    -Destination (Join-Path $install "Pasto.Windows.Tests.$manifestType") -Force
            }
        }
        if ($Package -eq 'baseline') {
            Copy-Item (Join-Path $base 'Microsoft.Windows.SDK.NET.dll'), (Join-Path $base 'WinRT.Runtime.dll') $install
            Copy-Item (Join-Path $base 'UglyToad.PdfPig*.dll') $install
        }
        $bench = Join-Path $install 'Pasto.Windows.Tests.exe'
        function Test-Program($name,$arguments) {
            $parameters=@{FilePath=$bench;WorkingDirectory=$install;Wait=$true;PassThru=$true;NoNewWindow=$true;
                RedirectStandardOutput="$results\$name.txt";RedirectStandardError="$results\$name-error.txt"}
            if ($arguments) { $parameters['ArgumentList']=$arguments }
            $status=Start-Process @parameters
            $checks[$name]=$status.ExitCode
            Write-Host "$name exit=$($status.ExitCode)"
            if ($status.ExitCode -ne 0) { Get-Content -Encoding UTF8 "$results\$name-error.txt" }
        }
        function Test-PrimaryEvidence($name, $arguments, [string[]]$states) {
            if ($selectedCases -and $name -notin $selectedCases) { return }
            Test-Program $name $arguments
            $missing = @($states | Where-Object {
                $image = Join-Path $results ($_ + '.png')
                !(Test-Path $image -PathType Leaf) -or (Get-Item $image).Length -eq 0
            })
            if ($missing.Count -gt 0) {
                $missing | Out-File "$results\$name-missing-screenshots.txt" -Encoding utf8
                if ($checks[$name] -eq 0) { $checks[$name] = 1 }
                Write-Warning ("Missing {0} screenshots: {1}" -f $name, ($missing -join ', '))
            }
        }
        if ($Package -eq 'setup') {
            Test-PrimaryEvidence 'global-hotkey-priority' '--verify-global-hotkey-priority' @(
                'hotkey-priority-history', 'hotkey-priority-stack')
            Test-PrimaryEvidence 'panel-native-backdrop' '--verify-panel-backdrop --native-comparison' @(
                'panel-composed-split', 'panel-composed-opaque', 'panel-composed-restored')
            Test-PrimaryEvidence 'panel-host-brush' '--verify-panel-backdrop --host-brush' @(
                'panel-host-brush-control', 'panel-host-brush-composed')
            Test-PrimaryEvidence 'panel-calibrated-brush' '--verify-panel-backdrop --calibrated-brush' @(
                'panel-calibrated-brush-control', 'panel-calibrated-brush-composed', 'panel-calibrated-brush-swapped')
            Test-PrimaryEvidence 'panel-calibrated-dark-brush' '--verify-panel-backdrop --calibrated-dark-brush' @(
                'panel-calibrated-dark-brush-control', 'panel-calibrated-dark-brush-composed', 'panel-calibrated-dark-brush-swapped')
            Test-PrimaryEvidence 'panel-calibrated-lifecycle' '--verify-panel-backdrop --calibrated-lifecycle' @(
                'panel-calibrated-sliding-in', 'panel-calibrated-first-open', 'panel-calibrated-theme-switch',
                'panel-calibrated-sliding-out', 'panel-calibrated-reopened')
            $stackBurst = ('--verify-stack-burst "' + (Join-Path $install 'Pasto.exe') + '"')
            Test-PrimaryEvidence 'settings-exclusion-save' '--verify-settings-exclusion-save' @(
                'settings-exclusions-before', 'settings-exclusions-added', 'settings-exclusions-selected',
                'settings-exclusions-removed', 'settings-exclusions-saved', 'settings-exclusions-scrolled')
            Test-PrimaryEvidence 'settings-privacy-save' '--verify-settings-privacy-save' @(
                'settings-privacy-save-before', 'settings-privacy-save-locked', 'settings-privacy-save-restored')
            Test-PrimaryEvidence 'settings-mcp' '--verify-settings-mcp' @(
                'settings-mcp-page-aligned', 'settings-mcp-sheet-light', 'settings-mcp-sheet-copied',
                'settings-mcp-sheet-dark', 'settings-mcp-sheet-narrow', 'settings-mcp-sheet-dismissed',
                'settings-mcp-sheet-reopened-during-copy', 'settings-mcp-sheet-copy-error')
            $stackReverse = ('--verify-stack-reverse-with-save "' + (Join-Path $install 'Pasto.exe') + '"')
            Test-PrimaryEvidence 'stack-reverse' $stackReverse @('stack-reverse-before', 'stack-reverse-reversed', 'stack-reverse-restored')
            Test-PrimaryEvidence 'stack-viewport' '--verify-stack-viewport' @(
                'stack-viewport-before', 'stack-viewport-reversed', 'stack-viewport-removed',
                'stack-viewport-appended', 'stack-viewport-prepended')
            $stackScroll = ('--verify-stack-scroll "' + (Join-Path $install 'Pasto.exe') + '"')
            Test-PrimaryEvidence 'stack-scroll' $stackScroll @(
                'stack-scroll-top', 'stack-scroll-fine', 'stack-scroll-end', 'stack-scroll-paste-head', 'stack-scroll-paste-target')
            $stackFileRows = ('--verify-stack-file-rows "' + (Join-Path $install 'Pasto.exe') + '"')
            Test-PrimaryEvidence 'stack-file-rows' $stackFileRows @('stack-file-rows-single', 'stack-file-rows-multiple', 'stack-file-rows-renamed')
            $stackReservation = ('--verify-stack-reservation "' + (Join-Path $install 'Pasto.exe') + '"')
            Test-PrimaryEvidence 'stack-reservation' $stackReservation @('stack-reservation-before', 'stack-reservation-remaining', 'stack-reservation-result')
            $stackFocus = ('--verify-stack-focus "' + (Join-Path $install 'Pasto.exe') + '"')
            Test-PrimaryEvidence 'stack-focus' $stackFocus @('stack-focus-before', 'stack-focus-returned', 'stack-focus-fresh')
            Test-PrimaryEvidence 'stack-burst' $stackBurst @('stack-burst-before', 'stack-burst-first', 'stack-burst-final')
            Test-PrimaryEvidence 'stack-placement' '--verify-stack-placement' @(
                'stack-placement-default', 'stack-placement-dragged', 'stack-placement-restored', 'stack-placement-written')
            Test-PrimaryEvidence 'stack-occurrences' '--verify-stack-occurrences' @(
                'stack-occurrences-light', 'stack-occurrences-dark', 'stack-occurrences-dark-menu',
                'stack-occurrences-removed', 'stack-occurrences-reversed')
            Test-PrimaryEvidence 'text-card-count' '--verify-text-card-length' @(
                'text-card-full-count', 'text-card-compact-count-hidden')
            Test-PrimaryEvidence 'rich-card-style' '--verify-rich-card-body' @(
                'rich-card-authored-style', 'rich-card-authored-style-dark', 'rich-card-style-scrolled-away', 'rich-card-style-reused', 'rich-card-style-after-edit')
            Test-PrimaryEvidence 'rtf-only' '--verify-rtf-only-capture' @('rtf-only-card', 'rtf-only-search')
            Test-PrimaryEvidence 'panel-paste-reopen' '--verify-panel-paste-reopen' @(
                'panel-paste-reopen-target-before', 'panel-paste-reopen-pending',
                'panel-paste-reopen-settled', 'panel-paste-reopen-target-after')
            Test-PrimaryEvidence 'paste-superseded-focus' '--verify-paste-superseded-focus' @(
                'panel-paste-superseded-target-before', 'panel-paste-superseded-held', 'panel-paste-superseded-released')
            Test-PrimaryEvidence 'paste-dismiss-escape' '--verify-paste-dismiss escape' @(
                'panel-paste-dismiss-escape-target-before', 'panel-paste-dismiss-escape-target-after')
            Test-PrimaryEvidence 'paste-dismiss-toggle' '--verify-paste-dismiss toggle' @(
                'panel-paste-dismiss-toggle-target-before', 'panel-paste-dismiss-toggle-target-after')
            Test-PrimaryEvidence 'panel-copy-supersession' '--verify-panel-copy-supersession' @(
                'panel-copy-decode-pending', 'panel-copy-new-selection', 'panel-copy-new-feedback')
            Test-PrimaryEvidence 'image-transfer-queue' '--verify-image-transfer-queue' @(
                'image-restore-decode-pending', 'image-restore-capture-during-decode', 'image-restore-committed', 'image-restore-new-system-copy')
            Test-PrimaryEvidence 'image-capture-queue' '--verify-image-capture-queue' @(
                'image-capture-encoding-pending', 'image-capture-history-copy', 'image-capture-committed-order',
                'history-restore-image-selected', 'history-restore-image-promoted')
            Test-PrimaryEvidence 'capture-source-icon' '--verify-capture-source-icon' @(
                'capture-source-icon-pending', 'capture-source-continued', 'capture-source-icon-restored')
            Test-PrimaryEvidence 'copy-feedback' '--verify-copy-feedback' @(
                'copy-feedback-general-locked', 'copy-feedback-explicit',
                'copy-feedback-enable', 'copy-feedback-general-enabled')
            Test-PrimaryEvidence 'card-context' '--verify-card-menu' @(
                'card-context-text', 'card-context-assignment', 'card-context-edit',
                'card-context-image', 'card-context-files')
            Test-PrimaryEvidence 'panel-height' '--verify-panel-resize' @(
                'panel-height-default', 'panel-height-overshoot', 'panel-height-settled',
                'panel-height-reset', 'panel-height-compact-overshoot', 'panel-height-compact-saved')
            Test-PrimaryEvidence 'panel-glass-height' '--verify-panel-resize --calibrated-backdrop' @(
                'panel-glass-height-default', 'panel-glass-height-overshoot', 'panel-glass-height-settled',
                'panel-glass-height-reset', 'panel-glass-height-compact-overshoot', 'panel-glass-height-compact-saved')
            Test-PrimaryEvidence 'more-menu' '--verify-more-menu' @(
                'more-menu-open', 'more-menu-pause-options', 'more-menu-resume', 'more-menu-paused-feedback', 'more-menu-resumed-feedback',
                'more-menu-capture-resumed', 'more-menu-about')
            Test-PrimaryEvidence 'primary-history-tab-menu' '--verify-primary-panel history-tab-menu' @(
                'primary-history-tab-menu-populated', 'primary-history-tab-menu-editing', 'primary-history-tab-menu-canceled',
                'primary-history-tab-menu-reopened', 'primary-history-tab-menu-saved', 'primary-history-tab-menu-renamed',
                'primary-history-tab-menu-confirm', 'primary-history-tab-menu-before-delete', 'primary-history-tab-menu-empty')
            Test-PrimaryEvidence 'clear-history-settings' '--verify-history-clear-settings' @(
                'clear-history-sheet', 'clear-history-cancelled', 'clear-history-empty-settings', 'clear-history-empty-panel',
                'clear-history-group-preserved', 'clear-history-check-focus-kept', 'clear-history-check-current-sheet')
            Test-PrimaryEvidence 'settings-retention' '--verify-settings-retention' @(
                'settings-retention-week', 'settings-retention-fortnight', 'settings-retention-drag',
                'settings-retention-two-months', 'settings-retention-one-day', 'settings-retention-dark')
            Test-PrimaryEvidence 'automatic-retention' '--verify-automatic-retention' @(
                'auto-retention-startup', 'auto-retention-capture-before', 'auto-retention-capture-after')
            Test-PrimaryEvidence 'primary-history-drop-retention' '--verify-primary-panel history-drop-retention' @(
                'history-retention-before', 'history-retention-after')
            Test-PrimaryEvidence 'primary-history-drop' '--verify-primary-panel history-drop' @(
                'history-drop-group-before', 'history-drop-target', 'history-drop-group-after', 'history-drop-history-after')
            Test-PrimaryEvidence 'primary-group-drop' '--verify-primary-panel group-drop' @(
                'group-drop-before', 'group-drop-target', 'group-drop-after',
                'group-drop-preview-before', 'group-drop-preview-after')
            Test-PrimaryEvidence 'primary-group-name' '--verify-primary-panel group-name' @(
                'primary-group-name-enter-editing', 'primary-group-name-enter-saved',
                'primary-group-name-outside-editing', 'primary-group-name-outside-saved',
                'primary-group-name-double-click-selected', 'primary-group-name-double-click-editing',
                'primary-group-name-double-click-canceled', 'primary-group-name-double-click-saved')
            Test-PrimaryEvidence 'settings-shortcut-punctuation' '--verify-settings-shortcut-punctuation' @(
                'settings-shortcut-punctuation-before', 'settings-shortcut-punctuation-after')
            Test-PrimaryEvidence 'settings-shortcut-layout' '--verify-settings-shortcut-layout' @(
                'settings-shortcut-layout-default', 'settings-shortcut-layout-long', 'settings-shortcut-layout-narrow')
            Test-PrimaryEvidence 'settings-shortcut-save' '--verify-settings-shortcut-save' @(
                'settings-shortcut-save-before', 'settings-shortcut-save-pending',
                'settings-shortcut-save-locked', 'settings-shortcut-save-recovered')
            Test-PrimaryEvidence 'settings-shortcut-availability' '--verify-settings-shortcut-availability' @(
                'settings-shortcut-availability-blocked', 'settings-shortcut-availability-stack-updated',
                'settings-shortcut-availability-rejected', 'settings-shortcut-availability-recovered')
            Test-PrimaryEvidence 'primary-preview-membership' '--verify-primary-panel preview-membership' @(
                'primary-preview-membership-unpinned', 'primary-preview-membership-red',
                'primary-preview-membership-blue', 'primary-preview-membership-cleared')
            Test-PrimaryEvidence 'primary-group-recolor' '--verify-primary-panel group-recolor' @(
                'primary-group-recolor-panel-before', 'primary-group-recolor-panel-after',
                'primary-group-recolor-preview-before', 'primary-group-recolor-preview-after')
            Test-PrimaryEvidence 'primary-group-palette' '--verify-primary-panel group-palette' @(
                'primary-group-palette-light', 'primary-group-palette-dark',
                'primary-group-palette-menu-light', 'primary-group-palette-menu-dark')
            Test-PrimaryEvidence 'primary-group-menu' '--verify-primary-panel group-menu' @(
                'primary-group-menu-empty', 'primary-group-menu-populated', 'primary-group-menu-confirm', 'primary-group-menu-colors')
            Test-PrimaryEvidence 'primary-group-color' '--verify-primary-panel group-color' @(
                'primary-group-color-before', 'primary-group-color-after')
            Test-PrimaryEvidence 'primary-tab-shades' '--verify-primary-panel tab-shades' @(
                'tab-shades-dark-selected', 'tab-shades-dark-selected-hover', 'tab-shades-dark-hover',
                'tab-shades-dark-pressed', 'tab-shades-light-selected')
            Test-PrimaryEvidence 'primary-group-keys' '--verify-primary-panel group-keys' @(
                'primary-group-keys-next', 'primary-group-keys-previous',
                'primary-group-keys-wrap-previous', 'primary-group-keys-wrap-next', 'primary-group-keys-search')
            Test-PrimaryEvidence 'primary-motion' '--verify-primary-panel motion' @(
                'primary-motion-open', 'primary-motion-close', 'primary-motion-reverse', 'primary-motion-settled')
            $nativePaste = ('--verify-native-paste "' + (Join-Path $install 'Pasto.exe') + '"')
            Test-PrimaryEvidence 'card-shortcut-hints' '--verify-card-shortcut-hints' @(
                'card-shortcut-hints-quick', 'card-shortcut-hints-combined', 'card-shortcut-hints-plain', 'card-shortcut-hints-released',
                'card-shortcut-hints-tail', 'card-shortcut-hints-remapped', 'card-shortcut-hints-compact-dark')
            Test-PrimaryEvidence 'preview-translation' '--verify-preview-translation' @(
                'preview-translation-menu', 'preview-translation-anchored', 'preview-translation-switched',
                'preview-translation-dismissed', 'preview-translation-detached', 'preview-translation-copied')
            Test-PrimaryEvidence 'preview-spelling-panel' '--verify-preview-spelling-panel' @(
                'preview-spelling-panel-menu', 'preview-spelling-panel-open', 'preview-spelling-panel-next',
                'preview-spelling-panel-ignore', 'preview-spelling-panel-guess', 'preview-spelling-panel-closed',
                'preview-spelling-panel-detached')
            Test-PrimaryEvidence 'preview-spelling-language' '--verify-preview-spelling-language' @(
                'preview-spelling-language-automatic', 'preview-spelling-language-picker',
                'preview-spelling-language-explicit', 'preview-spelling-language-restored')
            Test-PrimaryEvidence 'group-wheel' '--verify-group-wheel' @(
                'group-wheel-start', 'group-wheel-right', 'group-wheel-back')
            Test-PrimaryEvidence 'group-wheel-handoff' '--verify-group-wheel-handoff' @(
                'group-wheel-handoff-start', 'group-wheel-handoff-visible-first',
                'group-wheel-handoff-wrap-last', 'group-wheel-handoff-restored')
            $capturedRelease = '--verify-paste-captured-release "' + (Join-Path $install 'Pasto.exe') + '"'
            Test-PrimaryEvidence 'paste-captured-release' $capturedRelease @(
                'double-click-capture-held-panel', 'double-click-capture-outside-target',
                'double-click-capture-inside-target')
            Test-PrimaryEvidence 'capture-page-changes' '--verify-capture-page-changes' @(
                'capture-page-before', 'capture-page-removed', 'capture-page-replaced')
            Test-PrimaryEvidence 'shell-appearance-pair' '--verify-shell-appearance-pair' @(
                'shell-light-neutral-desktop', 'shell-light-translucent', 'shell-dark-opaque', 'shell-light-restored')
            Test-PrimaryEvidence 'panel-instant-toggle' '--verify-panel-instant-toggle' @(
                'panel-instant-toggle-reopened', 'panel-instant-toggle-typeahead')
            Test-PrimaryEvidence 'settings-shortcut-recording' '--verify-settings-shortcut-recording' @(
                'settings-shortcut-recording-prompt', 'settings-shortcut-recording-cancelled', 'settings-shortcut-recording-assigned')
            Test-PrimaryEvidence 'suggestion-handoff' '--verify-search-suggestion-handoff' @(
                'suggestion-handoff-unselected', 'suggestion-handoff-keyboard', 'suggestion-handoff-pointer')
            Test-PrimaryEvidence 'group-page-switch' '--verify-group-page-switch' @(
                'group-page-switch-history', 'group-page-switch-group', 'group-page-switch-returned')
            Test-PrimaryEvidence 'preview-spelling' '--verify-preview-spelling' @(
                'preview-spelling-menu', 'preview-spelling-first', 'preview-spelling-next',
                'preview-spelling-wrapped', 'preview-spelling-rich')
            Test-PrimaryEvidence 'preview-lookup' '--verify-preview-lookup' @(
                'preview-lookup-anchored', 'preview-lookup-missing', 'preview-lookup-detached', 'preview-lookup-chinese')
            Test-PrimaryEvidence 'preview-speech' '--verify-preview-speech' @(
                'preview-speech-anchored-idle', 'preview-speech-anchored-playing',
                'preview-speech-detached-playing', 'preview-speech-detached-full', 'preview-speech-detached-idle')
            Test-PrimaryEvidence 'preview-selection-share' '--verify-preview-selection-share' @(
                'preview-selection-share-menu-anchored', 'preview-selection-share-system-anchored',
                'preview-selection-share-menu-detached', 'preview-selection-share-system-detached', 'preview-selection-share-cancelled')
            Test-PrimaryEvidence 'preview-text-menu' '--verify-preview-text-menu' @(
                'preview-text-menu-word', 'preview-text-menu-selection', 'preview-text-menu-long', 'preview-text-menu-rich')
            Test-PrimaryEvidence 'long-text-preview' '--verify-long-text-preview' @(
                'long-text-preview-start', 'long-text-preview-tail', 'long-text-preview-detached')
            Test-PrimaryEvidence 'preview-text-counts' '--verify-preview-text-counts' @(
                'preview-text-counts-anchored', 'preview-text-counts-detached', 'preview-text-counts-rich')
            Test-PrimaryEvidence 'search-read-failure' '--verify-search-read-failure' @(
                'search-read-before-failure', 'search-read-failed', 'search-read-retrying',
                'search-read-recovered', 'search-read-real-empty')
            Test-PrimaryEvidence 'saved-link-artwork' '--verify-saved-link-artwork' @(
                'saved-link-artwork-card', 'saved-link-artwork-card-disabled', 'saved-link-artwork-card-reenabled',
                'saved-link-artwork-card-compact', 'saved-link-artwork-standalone',
                'saved-link-artwork-title-editor-cover', 'saved-link-artwork-title-editor-icon',
                'cards-press-selection-retained', 'cards-press-selection-collapsed', 'cards-drag-multiple-preview')
            Test-PrimaryEvidence 'source-icon-rebind' '--verify-source-icon-rebind' @(
                'source-icon-rebind-preset', 'source-icon-rebind-sampled', 'source-icon-rebind-missing', 'source-icon-rebind-compact',
                'source-icon-compact-unknown', 'source-icon-compact-known-no-artwork', 'source-icon-compact-grouped-unknown', 'card-bitmaps-rebound')
            Test-PrimaryEvidence 'saved-link-name' '--verify-saved-link-name' @(
                'saved-link-name-card', 'saved-link-name-card-disabled', 'saved-link-name-card-dark',
                'saved-link-name-standalone', 'saved-link-name-standalone-disabled')
            Test-PrimaryEvidence 'quick-paste-selection' '--verify-quick-paste-selection' @(
                'quick-paste-selection-before', 'quick-paste-selection-first', 'quick-paste-selection-promoted',
                'quick-paste-selection-tail', 'quick-paste-selection-tail-reset')
            $quickPasteRelease = ('--verify-quick-paste-release "' + (Join-Path $install 'Pasto.exe') + '"')
            Test-PrimaryEvidence 'primary-quick-paste-release' $quickPasteRelease @(
                'quick-paste-row-held', 'quick-paste-row-target', 'quick-paste-numpad-held', 'quick-paste-numpad-target')
            Test-PrimaryEvidence 'primary-native-paste' $nativePaste @(
                'native-paste-caret-before', 'native-paste-caret-after', 'native-paste-selection-before', 'native-paste-selection-after')
        }
        if (-not $PrimaryOnly -and -not $selectedCases) {
            if ($Package -eq 'setup') {
                $env:PASTO_REQUIRE_OCR = '1'
                Test-Program 'file-preview-art' '--verify-file-preview-art'
                Test-Program 'file-preview-size' '--verify-file-preview-size'
                Test-Program 'file-card-captions' '--verify-file-card-captions'
                Test-Program 'pdf-preview' '--verify-pdf-preview'
                Test-Program 'smoke' @()
                Test-Program 'closed-panel-capture' '--verify-closed-panel-capture'
                Test-Program 'paste-plain' ('--verify-plain-text-paste "' + (Join-Path $install 'Pasto.exe') + '"')
                Test-Program 'paste-direct' ('--verify-direct-paste "' + (Join-Path $install 'Pasto.exe') + '"')
                Test-Program 'paste-direct-busy-clipboard' '--verify-direct-paste-busy-clipboard'
                Test-Program 'paste-stack' ('--verify-stack-paste "' + (Join-Path $install 'Pasto.exe') + '"')
                Test-Program 'preview-share-data' '--verify-preview-share'
                if ($os.ProductType -eq 1) {
                Test-Program 'preview-share-sheet' '--verify-preview-share-sheet'
                Test-Program 'file-preview-explorer' '--verify-file-reveal'
            }
            }
            if ($Package -ne 'setup') { Test-Program 'panel-composed' '--verify-panel-backdrop' }
            if ($Package -eq 'setup') {
                Test-Program 'paste-press-release' ('--verify-paste-press-release "' + (Join-Path $install 'Pasto.exe') + '"')
            }
            Test-Program 'paste' ('--paste-performance "' + (Join-Path $install 'Pasto.exe') + '"')
            Test-Program 'panel' '--performance'
            Test-Program 'panel-mixed-media' '--performance-mixed-media'
            if ($Package -eq 'setup') {
                Test-Program 'panel-mixed-media-page-cache' '--performance-mixed-media --page-visual-cache'
            }
            if ($Package -eq 'setup' -and $os.ProductType -eq 1 -and [int]$os.BuildNumber -ge 22621) {
                Test-Program 'panel-mixed-media-native-backdrop' '--performance-mixed-media --native-backdrop'
            }
            Test-Program 'startup' '--startup-performance'
            Test-Program 'startup-retention' '--startup-retention-performance'
        }
    } catch {
        $_ | Out-String | Out-File "$results\runner-error.txt" -Encoding utf8
        throw
    } finally {
        try {
            $uninstaller = Join-Path $install 'Uninstall.exe'
            if (Test-Path -LiteralPath $uninstaller) {
                $uninstall = Start-Process $uninstaller -ArgumentList '/S' -Wait -PassThru
                $checks['uninstall'] = $uninstall.ExitCode
            }
        } catch {
            $checks['uninstall'] = 1
            $_ | Out-String | Out-File "$results\uninstall-error.txt" -Encoding utf8
        }
        $checks | ConvertTo-Json | Out-File "$results\exit-codes.json" -Encoding utf8
        $archive = Join-Path $work 'Pasto-QA-latest.zip'
        Compress-Archive -Path (Join-Path $results '*') -DestinationPath $archive -CompressionLevel Fastest
        if ((Get-Item -LiteralPath $archive).Length -gt 96MB) {
            throw "QA archive exceeds 96 MiB. The evidence is available at $results"
        }
        if ([IO.File]::Exists($latest)) { [IO.File]::Replace($archive, $latest, (Join-Path $work 'previous.zip')) }
        else { [IO.File]::Move($archive, $latest) }
        $published = $true
        try {
            $volume = Get-Volume -FileSystemLabel 'PASTOOUT' -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($volume.DriveLetter) {
                $backup = Join-Path ($volume.DriveLetter + ':\') 'Pasto-QA-latest.zip'
                Copy-Item -LiteralPath $latest -Destination $backup -Force
                Write-Host "Results copied to $backup"
            }
        } catch { Write-Warning $_.Exception.Message }
        Write-Host "Results: $latest"
    }
    if ($checks.Values | Where-Object { $_ -ne 0 }) { exit 1 }
} finally {
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
    $env:PASTO_SCREENSHOT_DIR = $oldScreenshots
    $env:PASTO_REQUIRE_OCR = $oldOcr
    try {
        if ($published -and -not (Test-Path $registry)) { Remove-Item -LiteralPath $work -Recurse -Force }
    } finally {
        if ($held) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
    }
}
