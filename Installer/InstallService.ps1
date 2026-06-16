<#
.SYNOPSIS
    Installs or uninstalls the Dynamic API Integration Windows Service.
.DESCRIPTION
    Builds the project and installs the service using InstallUtil.
    Run with -Uninstall to remove the service.
.PARAMETER Uninstall
    Switch to uninstall the service instead of installing.
.PARAMETER BuildPath
    Path to the built executable. Defaults to ..\bin\Release\DynamicApiIntegrationService.exe
.EXAMPLE
    .\InstallService.ps1
    .\InstallService.ps1 -Uninstall
#>

param(
    [switch]$Uninstall,
    [string]$BuildPath = "..\bin\Release\DynamicApiIntegrationService.exe"
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectDir = Resolve-Path (Join-Path $ScriptDir "..")
$ServiceName = "DynamicApiIntegrationService"

# Resolve the full path to the executable
$ExePath = Resolve-Path (Join-Path $ProjectDir $BuildPath) -ErrorAction SilentlyContinue
if (-not $ExePath) {
    $ExePath = Join-Path $ProjectDir "bin\Release\DynamicApiIntegrationService.exe"
}

if ($Uninstall) {
    Write-Host "Uninstalling service: $ServiceName" -ForegroundColor Yellow
    & "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\InstallUtil.exe" -u "`"$ExePath`""
    if ($LASTEXITCODE -eq 0) {
        Write-Host "Service uninstalled successfully." -ForegroundColor Green
    } else {
        Write-Host "Failed to uninstall service. Run as Administrator." -ForegroundColor Red
    }
    return
}

# Build the project
Write-Host "Building project in Release mode..." -ForegroundColor Cyan
Set-Location -Path $ProjectDir
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" `
    "DynamicApiIntegrationService.csproj" `
    /p:Configuration=Release `
    /t:Rebuild `
    /p:Platform="Any CPU" `
    /verbosity:minimal

if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed. Aborting installation." -ForegroundColor Red
    exit 1
}

# Verify the exe exists
if (-not (Test-Path $ExePath)) {
    Write-Host "Built executable not found at: $ExePath" -ForegroundColor Red
    Write-Host "Trying Debug configuration..."
    $ExePath = Join-Path $ProjectDir "bin\Debug\DynamicApiIntegrationService.exe"
    if (-not (Test-Path $ExePath)) {
        Write-Host "Executable not found. Build the project first." -ForegroundColor Red
        exit 1
    }
}

# Create log directory
$LogDir = "C:\ProgramData\DynamicApiIntegrationService\Logs"
if (-not (Test-Path $LogDir)) {
    New-Item -ItemType Directory -Path $LogDir -Force | Out-Null
    Write-Host "Created log directory: $LogDir" -ForegroundColor Cyan
}

# Install the service
Write-Host "Installing service: $ServiceName" -ForegroundColor Cyan
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\InstallUtil.exe" "`"$ExePath`""

if ($LASTEXITCODE -eq 0) {
    Write-Host "Service installed successfully." -ForegroundColor Green
    Write-Host "Starting service..." -ForegroundColor Cyan
    Start-Service -Name $ServiceName
    Write-Host "Service started." -ForegroundColor Green
    Write-Host "`nTo verify: Get-Service -Name $ServiceName" -ForegroundColor Gray
    Write-Host "To view logs: Get-Content '$LogDir\*.log' -Tail 10" -ForegroundColor Gray
} else {
    Write-Host "Failed to install service. Run PowerShell as Administrator." -ForegroundColor Red
}
