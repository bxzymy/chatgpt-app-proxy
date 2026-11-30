# Launch a configured ChatGPT / Claude desktop app with a local HTTP/Mixed proxy.
# Unofficial community project. No changes are made to system proxy settings or TUN.
[CmdletBinding()]
param(
    [ValidateRange(1, 65535)]
    [int] $Port = 7890,

    # Force-close an existing target instance so the new startup flags take effect.
    [switch] $ForceRestart,

    # Read-only package discovery for the native tray assistant. No proxy is contacted.
    [switch] $InspectOnly,

    # Optional machine-readable identity of the process observed after this launch.
    [string] $LaunchReportPath,

    # The manager opts into direct mode; the original CLI remains proxy-by-default.
    [switch] $Direct,

    # UTF-8 JSON array, encoded as base64. Values are arguments, never shell code.
    [string] $ArgumentsBase64,
    [string] $WorkingDirectory,

    [ValidateSet('ChatGPT', 'Claude')]
    [string] $Application = 'ChatGPT'
)

$ErrorActionPreference = 'Stop'
$proxy = "http://127.0.0.1:$Port"
$displayName = if ($Application -eq 'Claude') { 'Claude Code' } else { 'ChatGPT' }
$packageNames = if ($Application -eq 'Claude') { @('Claude', 'Anthropic.Claude') } else { @('OpenAI.Codex', 'OpenAI.ChatGPT-Desktop') }
$executablePattern = if ($Application -eq 'Claude') { '(?i)(^|[\\/])Claude\.exe$' } else { '(?i)(ChatGPT|Codex)\.exe$' }

try {
    if (-not $InspectOnly -and -not $Direct) {
        Write-Host "Checking local proxy listener: $proxy"
        $client = New-Object System.Net.Sockets.TcpClient
        $pending = $null
        try {
            $pending = $client.BeginConnect('127.0.0.1', $Port, $null, $null)
            if (-not $pending.AsyncWaitHandle.WaitOne(2000)) {
                throw "Proxy connection timed out: $proxy"
            }
            $client.EndConnect($pending)
        }
        finally {
            if ($pending) { $pending.AsyncWaitHandle.Close() }
            $client.Dispose()
        }
    }

    $packages = @(
        foreach ($name in $packageNames) {
            Get-AppxPackage -Name $name -ErrorAction SilentlyContinue
        }
    )
    $package = $packages | Sort-Object Version -Descending | Select-Object -First 1
    # Prefer the executable path reported by the installed Appx manifest.
    $executable = $null
    $appId = $null
    if ($package) { try {
        $manifest = Get-AppxPackageManifest -Package $package.PackageFullName
        $app = @($manifest.Package.Applications.Application) |
            Where-Object { $_.Executable -match $executablePattern } |
            Select-Object -First 1
        if ($app) {
            $appId = [string] $app.Id
            $executable = Join-Path $package.InstallLocation ([string] $app.Executable)
        }
    }
    catch {
        Write-Warning "Could not inspect the application manifest: $($_.Exception.Message)"
    } }

    if ($package -and (-not $executable -or -not (Test-Path -LiteralPath $executable -PathType Leaf))) {
        $relativeExecutables = if ($Application -eq 'Claude') { @('app\Claude.exe', 'Claude.exe') } else { @('app\ChatGPT.exe', 'ChatGPT.exe', 'app\Codex.exe', 'Codex.exe') }
        $executable = $relativeExecutables |
            ForEach-Object { Join-Path $package.InstallLocation $_ } |
            Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
            Select-Object -First 1
    }
    if (-not $package -and $Application -eq 'Claude') {
        $legacyRoot = Join-Path $env:LOCALAPPDATA 'AnthropicClaude'
        if (Test-Path -LiteralPath $legacyRoot -PathType Container) {
            $executable = Get-ChildItem -LiteralPath $legacyRoot -Directory -Filter 'app-*' |
                Sort-Object LastWriteTime -Descending |
                ForEach-Object { Join-Path $_.FullName 'Claude.exe' } |
                Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
            if (-not $executable -and (Test-Path -LiteralPath (Join-Path $legacyRoot 'Claude.exe') -PathType Leaf)) { $executable = Join-Path $legacyRoot 'Claude.exe' }
            if ($executable) { $package = [pscustomobject]@{ Name='Claude'; InstallLocation=$legacyRoot; PackageFamilyName='' } }
        }
    }
    if (-not $executable) {
        throw "$displayName desktop app was not found. Set its desktop EXE path in the application library."
    }

    if ($InspectOnly) {
        [pscustomobject]@{
            packageName = [string] $package.Name
            packageFullName = [string] $package.PackageFullName
            executablePath = [string] $executable
        } | ConvertTo-Json -Compress
        return
    }

    $processName = [System.IO.Path]::GetFileNameWithoutExtension($executable)
    function Get-TargetProcesses {
        Get-Process -Name $processName -ErrorAction SilentlyContinue | Where-Object {
            try { $_.Path -eq $executable } catch { $false }
        }
    }
    $existing = @(Get-TargetProcesses)
    if ($existing.Count -gt 0) {
        if (-not $ForceRestart) {
            throw "A $processName process is running. Quit the app completely, then retry; or run with -ForceRestart (may discard unsaved work)."
        }
        Write-Warning "Force-closing $($existing.Count) existing $processName process(es)."
        $existing | Stop-Process -Force -ErrorAction Stop
        Start-Sleep -Milliseconds 800
    }

    # These process-scoped variables are inherited only by child processes that support them.
    foreach ($name in @('HTTP_PROXY', 'HTTPS_PROXY', 'ALL_PROXY', 'http_proxy', 'https_proxy', 'all_proxy')) {
        [Environment]::SetEnvironmentVariable($name, $(if ($Direct) { $null } else { $proxy }), 'Process')
    }
    foreach ($name in @('NO_PROXY', 'no_proxy')) {
        [Environment]::SetEnvironmentVariable($name, $(if ($Direct) { $null } else { 'localhost,127.0.0.1,::1' }), 'Process')
    }

    $flags = @(if ($Direct) { '--no-proxy-server' } else {
        "--proxy-server=$proxy",
        '--proxy-bypass-list=localhost;127.0.0.1;[::1]',
        '--disable-quic'
    })
    if ($ArgumentsBase64) {
        $argumentJson = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($ArgumentsBase64))
        if ($argumentJson.TrimStart() -notmatch '^\[') { throw 'Extra arguments must be a JSON array.' }
        $extra = $argumentJson | ConvertFrom-Json
        foreach ($argument in $extra) {
            if ($argument -isnot [string] -or $argument.IndexOf([char]0) -ge 0) { throw 'Invalid extra argument.' }
            if ($argument -match '^--(proxy-server|proxy-bypass-list|no-proxy-server)(=|$)') { throw 'Proxy flags are managed by the selected policy.' }
            $flags += $argument
        }
    }
    if ($WorkingDirectory -and -not (Test-Path -LiteralPath $WorkingDirectory -PathType Container)) { throw 'Working directory does not exist.' }
    function ConvertTo-NativeArgument([string] $Value) {
        '"' + [regex]::Replace([regex]::Replace($Value, '(\\*)"', '$1$1\"'), '(\\+)$', '$1$1') + '"'
    }
    $nativeArguments = ($flags | ForEach-Object { ConvertTo-NativeArgument $_ }) -join ' '

    Write-Host $(if ($Direct) { "Launching $($package.Name) with direct policy" } else { "Launching $($package.Name) with $proxy" })
    $started = $false
    $launchBegan = [DateTime]::UtcNow
    $launchedProcess = $null
    try {
        $startOptions = @{ FilePath = $executable; ArgumentList = $nativeArguments; PassThru = $true; ErrorAction = 'Stop' }
        if ($WorkingDirectory) { $startOptions.WorkingDirectory = $WorkingDirectory }
        $launchedProcess = Start-Process @startOptions
        Start-Sleep -Seconds 2
        $started = [bool] (Get-TargetProcesses)
    }
    catch {
        Write-Warning "Direct launch failed: $($_.Exception.Message)"
    }

    # Debugging-oriented fallback; not guaranteed to work across MSIX releases.
    if (-not $started -and $appId -and (Get-Command Invoke-CommandInDesktopPackage -ErrorAction SilentlyContinue)) {
        Write-Warning 'Trying Microsoft Store package-context launch. This method is version-dependent.'
        Invoke-CommandInDesktopPackage -PackageFamilyName $package.PackageFamilyName `
            -AppId $appId -Command $executable -Args $nativeArguments -ErrorAction Stop | Out-Null
        Start-Sleep -Seconds 2
        $started = [bool] (Get-TargetProcesses)
    }

    if (-not $started) {
        throw "$displayName did not remain running. Check the desktop application entry."
    }

    if ($LaunchReportPath) {
        # A name match alone cannot establish process identity. Only record a live,
        # newly observed process at the resolved executable path.
        $candidates = @(
            if ($launchedProcess) { Get-Process -Id $launchedProcess.Id -ErrorAction SilentlyContinue }
            Get-Process -Name $processName -ErrorAction SilentlyContinue
        )
        $observed = $candidates | Where-Object {
            try {
                $_.Path -eq $executable -and $_.StartTime.ToUniversalTime() -ge $launchBegan.AddSeconds(-1)
            }
            catch { $false }
        } | Sort-Object StartTime | Select-Object -First 1
        if ($observed) {
            [pscustomobject]@{
                schemaVersion = 1
                processId = $observed.Id
                startTimeUtcTicks = $observed.StartTime.ToUniversalTime().Ticks.ToString()
                executablePath = [string] $executable
                port = $Port
            } | ConvertTo-Json -Compress | ForEach-Object {
                [IO.File]::WriteAllText($LaunchReportPath, $_, (New-Object Text.UTF8Encoding($false)))
            }
        }
    }

    Write-Host ''
    Write-Host $(if ($Direct) { "$displayName process detected. Direct policy requested." } else { "$displayName process detected. Proxy target: $proxy" })
}
catch {
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
