# Dot-source this file to activate repository-local tools in the current shell.
$ErrorActionPreference = 'Stop'
$devRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$env:DOTNET_ROOT = Join-Path $devRoot '.tools/dotnet'
$env:DOTNET_CLI_HOME = Join-Path $devRoot '.tools/dotnet-home'
$env:NUGET_PACKAGES = Join-Path $devRoot '.tools/nuget-packages'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_CLI_UI_LANGUAGE = 'en-US'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:PYTHONIOENCODING = 'utf-8'
if (($env:PATH -split ';') -notcontains $env:DOTNET_ROOT) {
    $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
}
