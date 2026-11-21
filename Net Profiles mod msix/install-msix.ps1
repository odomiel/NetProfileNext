<#
.SYNOPSIS
	Installs the MSIX package of Net Profiles mod.
.DESCRIPTION
	The package is signed with a self-signed certificate. Windows only installs it if the certificate is trusted,
	therefore NetProfilesMod.cer is added to the "Trusted People" of the computer (requires administrator rights,
	UAC prompt). Afterwards the package is installed for the current user.
#>
param(
	[string]$Folder = $PSScriptRoot
)

$ErrorActionPreference = 'Stop'
$Certificate = Join-Path $Folder 'NetProfilesMod.cer'
$Package = Get-ChildItem -LiteralPath $Folder -Filter 'NetProfilesMod*.msix' | Sort-Object Name -Descending | Select-Object -First 1
if (-not $Package -or -not (Test-Path -LiteralPath $Certificate)) { throw "Package or certificate not found in '$Folder'." }

$Thumbprint = (New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($Certificate)).Thumbprint
if (-not (Test-Path -Path ('Cert:\LocalMachine\TrustedPeople\' + $Thumbprint))) {
	Write-Host '-> Trusting the certificate of the package (UAC prompt)' -ForegroundColor Cyan
	$Command = 'Import-Certificate -FilePath ''' + $Certificate + ''' -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null'
	$Process = Start-Process -FilePath powershell.exe -Verb RunAs -Wait -PassThru `
		-ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command', $Command)
	if ($Process.ExitCode -ne 0) { throw 'The certificate could not be imported.' }
}

Write-Host ('-> Installing ' + $Package.Name) -ForegroundColor Cyan
Add-AppxPackage -Path $Package.FullName -ForceApplicationShutdown
Write-Host 'Net Profiles mod has been installed, it can be started from the start menu.' -ForegroundColor Green
