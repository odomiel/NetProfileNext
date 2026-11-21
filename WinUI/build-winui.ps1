<#
.SYNOPSIS
	Builds the WinUI version of Net Profiles mod.
.DESCRIPTION
	Requires the .NET 10 SDK. The program runs without installation (the .NET runtime and the Windows App SDK are
	included), the files are collected in dist-winui\<architecture>. Unless -NoPackage is given, an MSIX package is
	created additionally in dist-winui-msix (see "Net Profiles mod msix\build-msix.ps1").
#>
param(
	# x64, arm64 or both separated by a comma
	[string]$Architecture = 'x64',
	[switch]$NoPackage
)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$DotNet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
if (-not $DotNet) { $DotNet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe' }
if (-not (Test-Path -LiteralPath $DotNet)) { throw '.NET SDK not found, please install the .NET 10 SDK.' }

foreach ($Arch in ($Architecture -split ',' | ForEach-Object { $_.Trim().ToLowerInvariant() })) {
	if ($Arch -notin @('x64', 'arm64')) { throw "Unsupported architecture '$Arch'." }
	$Dist = Join-Path $Root "dist-winui\$Arch"
	if (Test-Path -LiteralPath $Dist) { Remove-Item -LiteralPath $Dist -Recurse -Force }
	Write-Host "-> Building for $Arch" -ForegroundColor Cyan
	# The elevated helper is placed next to the program, both include the same runtime
	& $DotNet publish (Join-Path $PSScriptRoot 'NetProfilesMod.Helper\NetProfilesMod.Helper.csproj') -nologo `
		-c Release -r "win-$Arch" --self-contained -o $Dist
	if ($LASTEXITCODE -ne 0) { throw 'Build of the helper failed.' }
	& $DotNet publish (Join-Path $PSScriptRoot 'NetProfilesMod.App\NetProfilesMod.App.csproj') -nologo `
		-c Release -r "win-$Arch" "-p:Platform=$Arch" -o $Dist
	if ($LASTEXITCODE -ne 0) { throw 'Build of the program failed.' }
	Get-ChildItem -LiteralPath $Dist -Filter *.pdb | Remove-Item -Force

	if (-not $NoPackage) {
		& (Join-Path $Root 'Net Profiles mod msix\build-msix.ps1') -Root $Root -Dist $Dist `
			-Output (Join-Path $Root 'dist-winui-msix') -Manifest (Join-Path $PSScriptRoot 'msix\AppxManifest.xml') `
			-Executable 'NetProfilesMod.exe' -Icon (Join-Path $PSScriptRoot 'NetProfilesMod.App\Assets\NetProfilesMod.ico') `
			-Architecture $Arch -ResourceIndex 'NetProfilesMod.pri'
	}
	Write-Host ''
	Write-Host "Program files: $Dist (start NetProfilesMod.exe)" -ForegroundColor Green
}