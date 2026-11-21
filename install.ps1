<#
.SYNOPSIS
	Installs Net Profiles mod on Windows 10/11 (alternative to the WiX installer).
.DESCRIPTION
	- copies the program files to the program files folder
	- creates the profiles folder in ProgramData, which is only writable by administrators (the service only applies
	  TCP/IP settings of profiles stored in this folder)
	- installs and starts the service "Net Profiles mod" that applies the TCP/IP settings
	- creates a start menu entry and an entry in "Installed apps"
	An existing installation is updated, profiles and settings are kept.
#>
param(
	[string]$Source = $PSScriptRoot,
	[string]$InstallDir = (Join-Path $env:ProgramFiles 'Net Profiles mod')
)

# Restart elevated if necessary (UAC prompt)
$Principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $Principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
	$ArgList = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-NoExit', '-File', "`"$PSCommandPath`"", '-Source', "`"$Source`"", '-InstallDir', "`"$InstallDir`"")
	Start-Process -FilePath powershell.exe -Verb RunAs -ArgumentList $ArgList
	exit
}

$ErrorActionPreference = 'Stop'
$Name = 'Net Profiles mod'
$Exe = "$Name.exe"

function Write-Step([string]$Text) { Write-Host "-> $Text" -ForegroundColor Cyan }

# .NET Framework 4.8 or newer (release 528040)
$NetRelease = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -ErrorAction SilentlyContinue).Release
if (-not $NetRelease -or $NetRelease -lt 528040) {
	throw '.NET Framework 4.8 is required.'
}
if (-not (Test-Path -LiteralPath (Join-Path $Source $Exe)) -or -not (Test-Path -LiteralPath (Join-Path $Source 'Service.exe'))) {
	throw "Program files not found in '$Source'. Run build.cmd first and start the installation from the folder 'dist'."
}

Write-Step 'Stopping running instances and the service'
Get-Process -Name $Name -ErrorAction SilentlyContinue | Stop-Process -Force
$Service = Get-Service -Name $Name -ErrorAction SilentlyContinue
if ($Service -and $Service.Status -ne 'Stopped') {
	Stop-Service -Name $Name -Force
	$Service.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
}

Write-Step "Copying program files to $InstallDir"
New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
Get-ChildItem -LiteralPath $Source | Where-Object { $_.Name -notin @('install.ps1', 'install.cmd') } |
	Copy-Item -Destination $InstallDir -Recurse -Force
# Remove the "downloaded from the internet" marker, otherwise Windows may block the files
Get-ChildItem -LiteralPath $InstallDir -Recurse -File | Unblock-File

Write-Step 'Creating the profiles folder'
$DataDir = Join-Path $env:ProgramData $Name
$ProfilesDir = Join-Path $DataDir 'profiles'
New-Item -ItemType Directory -Force -Path $ProfilesDir | Out-Null
# Only administrators and SYSTEM may modify profiles, all users may read them (same permissions as the WiX installer)
$Acl = New-Object System.Security.AccessControl.DirectorySecurity
$Acl.SetAccessRuleProtection($true, $false)
$Inherit = [System.Security.AccessControl.InheritanceFlags]'ContainerInherit, ObjectInherit'
$NoPropagation = [System.Security.AccessControl.PropagationFlags]::None
foreach ($Entry in @(
		@('S-1-5-18', 'FullControl'),       # SYSTEM
		@('S-1-5-32-544', 'FullControl'),   # Administrators
		@('S-1-1-0', 'ReadAndExecute'))) {  # Everyone
	$Sid = New-Object System.Security.Principal.SecurityIdentifier($Entry[0])
	$Rule = New-Object System.Security.AccessControl.FileSystemAccessRule($Sid, $Entry[1], $Inherit, $NoPropagation, 'Allow')
	$Acl.AddAccessRule($Rule)
}
Set-Acl -LiteralPath $ProfilesDir -AclObject $Acl

Write-Step 'Installing the service'
$ServicePath = '"' + (Join-Path $InstallDir 'Service.exe') + '"'
if (-not $Service) {
	New-Service -Name $Name -BinaryPathName $ServicePath -DisplayName $Name `
		-Description 'Helper for TCP/IP settings' -StartupType Automatic | Out-Null
} else {
	& sc.exe config "$Name" binPath= $ServicePath start= auto | Out-Null
}
# Restart the service if it fails
& sc.exe failure "$Name" reset= 86400 actions= restart/5000/restart/5000/restart/5000 | Out-Null
Start-Service -Name $Name

Write-Step 'Creating the start menu entry'
$StartMenuDir = Join-Path $env:ProgramData "Microsoft\Windows\Start Menu\Programs\$Name"
New-Item -ItemType Directory -Force -Path $StartMenuDir | Out-Null
$Shell = New-Object -ComObject WScript.Shell
$Shortcut = $Shell.CreateShortcut((Join-Path $StartMenuDir "$Name.lnk"))
$Shortcut.TargetPath = Join-Path $InstallDir $Exe
$Shortcut.WorkingDirectory = $InstallDir
$Shortcut.Description = $Name
$Shortcut.Save()

Write-Step 'Registering the uninstaller'
$Version = (Get-Item -LiteralPath (Join-Path $InstallDir $Exe)).VersionInfo.FileVersion
$UninstallKey = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\$Name"
New-Item -Path $UninstallKey -Force | Out-Null
$UninstallScript = Join-Path $InstallDir 'uninstall.ps1'
$Values = @{
	DisplayName     = $Name
	DisplayVersion  = $Version
	DisplayIcon     = (Join-Path $InstallDir $Exe)
	Publisher       = 'Net Profiles mod'
	InstallLocation = $InstallDir
	UninstallString = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$UninstallScript`""
	URLInfoAbout    = 'https://github.com/netprofilesmod/netprofilesmod'
}
foreach ($Key in $Values.Keys) { Set-ItemProperty -Path $UninstallKey -Name $Key -Value $Values[$Key] }
Set-ItemProperty -Path $UninstallKey -Name NoModify -Value 1 -Type DWord
Set-ItemProperty -Path $UninstallKey -Name NoRepair -Value 1 -Type DWord

Write-Host ''
Write-Host "$Name $Version has been installed." -ForegroundColor Green
