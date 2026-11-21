<#
.SYNOPSIS
	Removes Net Profiles mod installed with install.ps1.
.PARAMETER RemoveProfiles
	Also deletes the profiles and settings in ProgramData.
#>
param(
	[switch]$RemoveProfiles
)

# Restart elevated if necessary (UAC prompt)
$Principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $Principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
	$ArgList = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"")
	if ($RemoveProfiles) { $ArgList += '-RemoveProfiles' }
	Start-Process -FilePath powershell.exe -Verb RunAs -ArgumentList $ArgList
	exit
}

$ErrorActionPreference = 'Stop'
$Name = 'Net Profiles mod'
$UninstallKey = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\$Name"
$InstallDir = (Get-ItemProperty -Path $UninstallKey -ErrorAction SilentlyContinue).InstallLocation
if (-not $InstallDir) { $InstallDir = Join-Path $env:ProgramFiles $Name }

Get-Process -Name $Name -ErrorAction SilentlyContinue | Stop-Process -Force

if (Get-Service -Name $Name -ErrorAction SilentlyContinue) {
	Stop-Service -Name $Name -Force -ErrorAction SilentlyContinue
	& sc.exe delete "$Name" | Out-Null
}

# Autostart entry of the current user (option "Run when I log in to Windows")
Remove-ItemProperty -Path 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run' -Name $Name -ErrorAction SilentlyContinue

Remove-Item -LiteralPath (Join-Path $env:ProgramData "Microsoft\Windows\Start Menu\Programs\$Name") -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -Path $UninstallKey -Recurse -Force -ErrorAction SilentlyContinue

# The script may run from the installation folder
Set-Location -LiteralPath $env:TEMP
if (Test-Path -LiteralPath (Join-Path $InstallDir "$Name.exe")) {
	Remove-Item -LiteralPath $InstallDir -Recurse -Force
}

if ($RemoveProfiles) {
	Remove-Item -LiteralPath (Join-Path $env:ProgramData $Name) -Recurse -Force -ErrorAction SilentlyContinue
} else {
	Write-Host "Profiles and settings have been kept in $(Join-Path $env:ProgramData $Name)."
}
Write-Host "$Name has been removed." -ForegroundColor Green
