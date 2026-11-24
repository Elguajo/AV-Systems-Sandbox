# Publishes AV Systems Sandbox as a self-contained Windows x64 app and installs it for the current user.
# No admin rights, registry entries or uninstaller: the app lives in one folder plus Start menu/desktop shortcuts.
#   powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Install-Local.ps1
#   powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Install-Local.ps1 -Uninstall
param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'Programs\AV Systems Sandbox'),
    [string]$Dotnet = 'dotnet',
    [switch]$NoDesktopShortcut,
    [switch]$Uninstall
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$name = 'AV Systems Sandbox'
$shortcuts = @(
    (Join-Path ([Environment]::GetFolderPath('Programs')) "$name.lnk"),
    (Join-Path ([Environment]::GetFolderPath('Desktop')) "$name.lnk"))

$running = Get-Process AvSandbox -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($InstallDir, [StringComparison]::OrdinalIgnoreCase) }
if ($running) { throw "Close the installed $name (PID $($running.Id -join ', ')) first; its unsaved layout would be lost." }

if ($Uninstall) {
    foreach ($link in $shortcuts) { if (Test-Path $link) { Remove-Item $link } }
    if (Test-Path $InstallDir) { Remove-Item -Recurse $InstallDir }
    Write-Output "Removed $InstallDir and its shortcuts."
    return
}

$staging = Join-Path $root 'artifacts\publish\win-x64'
if (Test-Path $staging) { Remove-Item -Recurse $staging }
& $Dotnet publish (Join-Path $root 'src\AvSandbox\AvSandbox.csproj') -c Release -r win-x64 --self-contained true -o $staging -nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }

New-Item -ItemType Directory -Force $InstallDir | Out-Null
robocopy $staging $InstallDir /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "Copying to $InstallDir failed (robocopy $LASTEXITCODE)." }

$exe = Join-Path $InstallDir 'AvSandbox.exe'
$shell = New-Object -ComObject WScript.Shell
foreach ($link in $shortcuts) {
    if ($NoDesktopShortcut -and $link -like '*Desktop*') { continue }
    $shortcut = $shell.CreateShortcut($link)
    $shortcut.TargetPath = $exe; $shortcut.WorkingDirectory = $InstallDir; $shortcut.IconLocation = "$exe,0"
    $shortcut.Description = 'AV-лаборатория: сборка и коммутация учебных AV-систем'
    $shortcut.Save()
}
Write-Output "Installed $name to $InstallDir"
