# Entry point .mcp.json actually launches. `/plugin install` only copies files - it never runs a
# build step - so the compiled server DLL usually doesn't exist yet on a fresh install. This script
# builds on first launch (self-healing a missing vendored submodule too) and then hands off to the
# real server. First launch is slow (a real compile); every launch after is instant since the DLL
# already exists.
#
# IMPORTANT: MCP stdio requires stdout to stay pure JSON-RPC. Every diagnostic line in this script
# must go to stderr - never Write-Host/Write-Output - until we exec the actual server at the bottom.

$ErrorActionPreference = 'Stop'
$ServerDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$Dll = Join-Path $ServerDir 'bin\Release\net10.0\FModelMcpServer.dll'
$VendorMarker = Join-Path $ServerDir 'vendor\CUE4Parse\CUE4Parse\CUE4Parse.csproj'
$PinnedSha = 'c7e78422ec4858036c9bba5d9d3c55eb197f93c9'

function Write-Log([string]$Message) {
    [Console]::Error.WriteLine("[fmodel-mcp ensure-built] $Message")
}

function Ensure-Vendor {
    if (Test-Path $VendorMarker) { return }

    Write-Log "Vendored CUE4Parse source missing - fetching it (one-time)..."

    $usedGit = $false
    $repoGitDir = Join-Path (Split-Path -Parent $ServerDir) '.git'
    if (Test-Path $repoGitDir) {
        Push-Location $ServerDir
        try {
            git submodule update --init --recursive 2>&1 | ForEach-Object { Write-Log $_ }
            if ($LASTEXITCODE -eq 0 -and (Test-Path $VendorMarker)) { $usedGit = $true }
        } catch {
            Write-Log "git submodule update failed: $_"
        } finally {
            Pop-Location
        }
    }

    if (-not $usedGit) {
        # Plugin installers that copy files rather than preserve a live git clone won't have
        # submodule content or even a .git directory to work with - fall back to downloading the
        # exact pinned CUE4Parse commit directly from GitHub as a plain archive.
        Write-Log "Falling back to downloading CUE4Parse directly from GitHub (pinned commit $PinnedSha)..."
        $zipUrl = "https://github.com/FabianFG/CUE4Parse/archive/$PinnedSha.zip"
        $tmpZip = Join-Path $env:TEMP "CUE4Parse-$PinnedSha.zip"
        $tmpExtract = Join-Path $env:TEMP "CUE4Parse-$PinnedSha-extract"

        Invoke-WebRequest -Uri $zipUrl -OutFile $tmpZip -UseBasicParsing
        if (Test-Path $tmpExtract) { Remove-Item -Recurse -Force $tmpExtract }
        Expand-Archive -Path $tmpZip -DestinationPath $tmpExtract

        $extractedRoot = Get-ChildItem $tmpExtract | Select-Object -First 1
        $vendorDir = Join-Path $ServerDir 'vendor\CUE4Parse'
        if (Test-Path $vendorDir) { Remove-Item -Recurse -Force $vendorDir }
        New-Item -ItemType Directory -Path (Split-Path -Parent $vendorDir) -Force | Out-Null
        Move-Item $extractedRoot.FullName $vendorDir

        Remove-Item $tmpZip -Force -ErrorAction SilentlyContinue
        Remove-Item -Recurse -Force $tmpExtract -ErrorAction SilentlyContinue
    }

    if (-not (Test-Path $VendorMarker)) {
        Write-Log "ERROR: could not fetch CUE4Parse source. Check your network connection, or run manually from $ServerDir :"
        Write-Log "  git submodule update --init --recursive"
        exit 1
    }
}

if (-not (Test-Path $Dll)) {
    Write-Log "Server not built yet - building now (first run only, can take a minute or two)..."

    Ensure-Vendor

    $sdks = (dotnet --list-sdks 2>&1)
    if (-not ($sdks -match '(^|\s)10\.')) {
        Write-Log "ERROR: .NET 10 SDK not found. Installed SDKs:"
        $sdks | ForEach-Object { Write-Log "  $_" }
        Write-Log "Install it (e.g. 'winget install Microsoft.DotNet.SDK.10') and restart Claude Code."
        exit 1
    }

    Push-Location $ServerDir
    try {
        dotnet build -c Release 2>&1 | ForEach-Object { Write-Log $_ }
        if ($LASTEXITCODE -ne 0) {
            Write-Log "ERROR: build failed (exit code $LASTEXITCODE). See log above."
            exit $LASTEXITCODE
        }
    } finally {
        Pop-Location
    }

    Write-Log "Build complete."
}

& dotnet $Dll @args
exit $LASTEXITCODE
