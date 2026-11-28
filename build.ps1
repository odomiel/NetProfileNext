# NetProfileNext - network profiles for Windows
# Copyright (C) 2026 Mirik
# Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
# SPDX-License-Identifier: GPL-3.0-or-later
# See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

<#
.SYNOPSIS
	Builds NetProfileNext as a single executable that runs without installation.
.DESCRIPTION
	Requires the .NET 10 SDK. The .NET runtime and the Windows App SDK are included in the executable.
	Result: dist\NetProfileNext-<version>.exe (x64) and, with -Architecture arm64 or x64,arm64,
	dist\arm64\NetProfileNext-<version>.exe.
	The files for a release (see release.sh, x64 only) are collected in dist\release: NetProfileNext-<version>.exe and
	SHA256SUMS.txt.
#>
param(
	# x64, arm64 or both separated by a comma
	[string]$Architecture = 'x64'
)

$ErrorActionPreference = 'Stop'
$DotNet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
if (-not $DotNet) { $DotNet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe' }
if (-not (Test-Path -LiteralPath $DotNet)) { throw '.NET SDK not found, please install the .NET 10 SDK.' }
$Version = ([xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot 'src\NetProfileNext\NetProfileNext.csproj') -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1

# Always a clean build: an incremental publish can reuse the trimmed assemblies of a previous build and miss
# libraries that were referenced since then (FileNotFoundException at run time)
foreach ($Project in 'NetProfileNext', 'NetProfileNext.Core') {
	foreach ($Folder in 'bin', 'obj') {
		$Path = Join-Path $PSScriptRoot "src\$Project\$Folder"
		if (Test-Path -LiteralPath $Path) { Remove-Item -LiteralPath $Path -Recurse -Force }
	}
}

foreach ($Arch in ($Architecture -split ',' | ForEach-Object { $_.Trim().ToLowerInvariant() })) {
	if ($Arch -notin @('x64', 'arm64')) { throw "Unsupported architecture '$Arch'." }
	$Dist = Join-Path $PSScriptRoot 'dist'
	if ($Arch -ne 'x64') { $Dist = Join-Path $Dist $Arch }
	$Publish = Join-Path $PSScriptRoot "src\NetProfileNext\bin\publish\$Arch"
	Write-Host "-> Building for $Arch" -ForegroundColor Cyan
	& $DotNet publish (Join-Path $PSScriptRoot 'src\NetProfileNext\NetProfileNext.csproj') -nologo `
		-c Release -r "win-$Arch" "-p:Platform=$Arch" -o $Publish
	if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
	New-Item -ItemType Directory -Force -Path $Dist | Out-Null
	# Only the executable of this build stays in the folder, named with its version
	Get-ChildItem -LiteralPath $Dist -Filter 'NetProfileNext*.exe' -File | Remove-Item -Force
	$Program = Join-Path $Dist "NetProfileNext-$Version.exe"
	Copy-Item -LiteralPath (Join-Path $Publish 'NetProfileNext.exe') -Destination $Program -Force
	Write-Host "Program: $Program" -ForegroundColor Green

	# Releases contain only the x64 version
	if ($Arch -ne 'x64') { continue }
	$Release = Join-Path $PSScriptRoot 'dist\release'
	New-Item -ItemType Directory -Force -Path $Release | Out-Null
	Copy-Item -LiteralPath $Program -Destination $Release -Force
}

# Checksums of the release files of this version (LF line endings, format of sha256sum)
$Sums = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'dist\release') -Filter "NetProfileNext-$Version.exe" | Sort-Object Name |
	ForEach-Object { '{0}  {1}' -f (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name }
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'dist\release\SHA256SUMS.txt'), (($Sums -join "`n") + "`n"))