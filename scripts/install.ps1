# Builds a release copy of Sequencer Lighting, installs it for the current user and starts it.
# Re-run after pulling changes to update. Needs the .NET 10 SDK to build and the .NET 10 Desktop Runtime to run.
param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'Programs\SequencerLighting'),
    [switch]$NoAutoStart
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repo 'src\SequencerLighting.App\SequencerLighting.App.csproj'
$staging = Join-Path ([IO.Path]::GetTempPath()) "SequencerLighting-publish-$PID"

Write-Host "Building release..."
dotnet publish $project -c Release -o $staging --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)." }

$running = Get-Process SequencerLighting -ErrorAction SilentlyContinue
if ($running) {
    Write-Host "Stopping the running copy..."
    $running | Stop-Process -Force
    $running | Wait-Process -Timeout 10 -ErrorAction SilentlyContinue
}

New-Item -ItemType Directory -Force $InstallDir | Out-Null
Copy-Item (Join-Path $staging '*') $InstallDir -Recurse -Force
Remove-Item $staging -Recurse -Force
$exe = Join-Path $InstallDir 'SequencerLighting.exe'

$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if ($NoAutoStart) {
    Remove-ItemProperty $runKey -Name SequencerLighting -ErrorAction SilentlyContinue
} else {
    Set-ItemProperty $runKey -Name SequencerLighting -Value "`"$exe`" --tray"
}

Start-Process $exe -ArgumentList '--tray'
Write-Host "Installed to $exe and started (look for the keyboard icon in the tray)."
if (-not $NoAutoStart) { Write-Host "It will start with Windows." }
