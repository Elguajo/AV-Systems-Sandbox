[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Windows is required for a directory junction.' }
$cacheRoot = Join-Path $env:LOCALAPPDATA 'AVSystemsSandbox'
$cachePath = Join-Path $cacheRoot 'dev-tools'
$workspaceRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$sourcePath = Join-Path $workspaceRoot '.tools'
$backupPath = Join-Path $workspaceRoot '.tools-migration-backup'
$markerPath = Join-Path $cacheRoot 'migration-source.txt'
function Resolve-ActualDirectory([string]$directoryPath) {
    $resolvedDirectory = & python -c "from pathlib import Path; import sys; print(Path(sys.argv[1]).resolve())" $directoryPath
    if ($LASTEXITCODE -ne 0) { throw 'Could not resolve tool-cache location.' }
    return [string]$resolvedDirectory
}
if (Test-Path -LiteralPath $sourcePath) {
    $sourceItem = Get-Item -LiteralPath $sourcePath -Force
    if ($sourceItem.Attributes -band [IO.FileAttributes]::ReparsePoint) {
        $actualCache = Resolve-ActualDirectory $cachePath
        if ((Resolve-ActualDirectory ([string]$sourceItem.Target)) -ne $actualCache) {
            throw 'Existing .tools link targets another cache; it was left unchanged.'
        }
        if ([IO.Path]::GetFullPath([string]$sourceItem.Target) -ne $actualCache) {
            # Non-recursive Delete removes only this verified junction, never its target contents.
            $oldTarget = [string]$sourceItem.Target
            [IO.Directory]::Delete($sourcePath)
            try { New-Item -ItemType Junction -Path $sourcePath -Target $actualCache | Out-Null }
            catch { New-Item -ItemType Junction -Path $sourcePath -Target $oldTarget | Out-Null; throw }
        }
        Write-Host "Tools already stored at $actualCache"
        return
    }
    if (Test-Path -LiteralPath $backupPath) { throw 'Migration backup already exists. Inspect it before retrying.' }
    if (Test-Path -LiteralPath $cachePath) {
        if (-not (Test-Path -LiteralPath $markerPath) -or (Get-Content -LiteralPath $markerPath -Raw).Trim() -ne $sourcePath) {
            throw 'Destination cache already exists. It was not overwritten.'
        }
    }
    New-Item -ItemType Directory -Path $cachePath -Force | Out-Null
    Set-Content -LiteralPath $markerPath -Value $sourcePath -Encoding utf8
    & robocopy.exe $sourcePath $cachePath /E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /XJ /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -ge 8) { throw 'Copy failed; original tools are unchanged. Destination retained for inspection.' }
    & python (Join-Path $PSScriptRoot 'verify-tool-copy.py') $sourcePath $cachePath
    if ($LASTEXITCODE -ne 0) { throw 'Stable copy verification failed; original tools unchanged.' }
    # Both rename and subsequent deletion are restricted to the checked workspace child.
    if ([IO.Path]::GetFullPath($sourcePath) -ne (Join-Path $workspaceRoot '.tools')) { throw 'Unexpected source path.' }
    # Rename is atomic on this volume; Move-Item can partially move directory contents on a lock failure.
    Rename-Item -LiteralPath $sourcePath -NewName '.tools-migration-backup'
    try {
        New-Item -ItemType Junction -Path $sourcePath -Target (Resolve-ActualDirectory $cachePath) | Out-Null
    } catch {
        Rename-Item -LiteralPath $backupPath -NewName '.tools'
        throw
    }
    $backupItem = Get-Item -LiteralPath $backupPath -Force
    if (($backupItem.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $backupItem.FullName -ne (Join-Path $workspaceRoot '.tools-migration-backup')) {
        throw 'Unexpected backup target. Verified copy and junction retained; backup not deleted.'
    }
    Remove-Item -LiteralPath $backupItem.FullName -Recurse -Force
    Remove-Item -LiteralPath $markerPath
    Write-Host "Moved verified tools to $cachePath"
} else {
    New-Item -ItemType Directory -Path $cachePath -Force | Out-Null
    New-Item -ItemType Junction -Path $sourcePath -Target (Resolve-ActualDirectory $cachePath) | Out-Null
    Write-Host "Local tool cache: $cachePath"
}
