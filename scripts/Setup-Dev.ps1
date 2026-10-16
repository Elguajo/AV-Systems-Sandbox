[CmdletBinding()]
param([switch]$CheckOnly, [switch]$WithMockups)
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT' -or -not [Environment]::Is64BitOperatingSystem) {
    throw 'This bootstrap supports Windows x64. Other platforms are not yet verified.'
}
$devRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$toolSpec = Get-Content -LiteralPath (Join-Path $devRoot 'eng/dev-tools.json') -Raw | ConvertFrom-Json
$sdkSpec = Get-Content -LiteralPath (Join-Path $devRoot 'global.json') -Raw | ConvertFrom-Json
if ($sdkSpec.sdk.version -ne $toolSpec.sdk.version) { throw 'SDK pins disagree: global.json and eng/dev-tools.json.' }
if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw 'Install Git for Windows, reopen PowerShell, and retry.' }
$pythonCommand = Get-Command python -ErrorAction SilentlyContinue
if (-not $pythonCommand) { throw 'Install Python 3.10+ with PATH enabled, reopen PowerShell, and retry.' }
& $pythonCommand.Source -c "import sys; sys.exit(0 if sys.version_info >= (3, 10) else 1)"
if ($LASTEXITCODE -ne 0) { throw 'Python 3.10+ is required.' }
if (-not $CheckOnly) { & (Join-Path $PSScriptRoot 'Move-ToolsToLocalCache.ps1') }
. (Join-Path $PSScriptRoot 'Enter-DevShell.ps1')
$dotnetPath = Join-Path $env:DOTNET_ROOT 'dotnet.exe'
$sdkPresent = $false
if (Test-Path -LiteralPath $dotnetPath) {
    $sdkList = @(& $dotnetPath --list-sdks)
    if ($LASTEXITCODE -ne 0) { throw 'Local dotnet could not list SDKs.' }
    $sdkPresent = [bool]($sdkList | Where-Object { $_ -match ('^' + [regex]::Escape($toolSpec.sdk.version) + ' ') })
}
if (-not $sdkPresent) {
    if ($CheckOnly) { throw 'Pinned local SDK missing. Run scripts/Setup-Dev.ps1 without -CheckOnly.' }
    $downloadDir = Join-Path $devRoot '.tools/downloads'
    New-Item -ItemType Directory -Path $downloadDir -Force | Out-Null
    $installerPath = Join-Path $downloadDir 'dotnet-install.ps1'
    Invoke-WebRequest -Uri $toolSpec.sdk.installer_url -OutFile $installerPath -UseBasicParsing
    $actualHash = (Get-FileHash -LiteralPath $installerPath -Algorithm SHA256).Hash
    if ($actualHash -ne $toolSpec.sdk.installer_sha256) { throw 'Installer checksum mismatch; installer was not executed.' }
    & $installerPath -Version $toolSpec.sdk.version -Architecture x64 -InstallDir $env:DOTNET_ROOT -NoPath
    if ($LASTEXITCODE -ne 0) { throw 'SDK installation failed.' }
}
Push-Location $devRoot
try {
    & $dotnetPath --version
    if ($LASTEXITCODE -ne 0) { throw 'Pinned SDK could not run.' }
    $installed = @(& $dotnetPath new uninstall 2>&1) -join "`n"
    if ($LASTEXITCODE -ne 0) { throw 'Could not query installed templates.' }
    $templatePattern = '(?s)Avalonia\.Templates\s*\r?\n\s*Version:\s*' + [regex]::Escape($toolSpec.avalonia_templates) + '(?:\s|$)'
    if ($installed -notmatch $templatePattern) {
        if ($CheckOnly) { throw 'Pinned Avalonia templates missing. Run setup without -CheckOnly.' }
        & $dotnetPath new install "Avalonia.Templates@$($toolSpec.avalonia_templates)" --nuget-source https://api.nuget.org/v3/index.json
        if ($LASTEXITCODE -ne 0) { throw 'Template installation failed.' }
    }
    if ($WithMockups) {
        $venvPython = Join-Path $devRoot '.tools/mockups-venv/Scripts/python.exe'
        if (-not (Test-Path -LiteralPath $venvPython)) {
            if ($CheckOnly) { throw 'Mockup environment missing. Run setup with -WithMockups.' }
            & $pythonCommand.Source -m venv (Join-Path $devRoot '.tools/mockups-venv')
            if ($LASTEXITCODE -ne 0) { throw 'Could not create mockup environment.' }
        }
        if (-not $CheckOnly) {
            & $venvPython -m pip install --disable-pip-version-check -r (Join-Path $devRoot 'eng/mockups-requirements.txt')
            if ($LASTEXITCODE -ne 0) { throw 'Mockup dependencies failed to install.' }
        }
        & $venvPython -c "import PIL; assert PIL.__version__ == '12.3.0'; print('Pillow ' + PIL.__version__)"
        if ($LASTEXITCODE -ne 0) { throw 'Mockup dependency check failed.' }
    }
    & $pythonCommand.Source .progressive/tools/audit.py --root .
    if ($LASTEXITCODE -ne 0) { throw 'Project Runtime audit failed.' }
    Write-Host 'Development tools verified. Activate this shell: . ./scripts/Enter-DevShell.ps1'
    Write-Host 'Application source, build and runtime verification remain separate from tooling setup.'
} finally { Pop-Location }
