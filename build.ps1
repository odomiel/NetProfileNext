<#
.SYNOPSIS
	Builds NetProfileNext as a single executable that runs without installation.
.DESCRIPTION
	Requires the .NET 10 SDK. The .NET runtime and the Windows App SDK are included in the executable.
	Result: dist\NetProfileNext.exe (x64) and, with -Architecture arm64 or x64,arm64, dist\arm64\NetProfileNext.exe.
#>
param(
	# x64, arm64 or both separated by a comma
	[string]$Architecture = 'x64'
)

$ErrorActionPreference = 'Stop'
$DotNet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
if (-not $DotNet) { $DotNet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe' }
if (-not (Test-Path -LiteralPath $DotNet)) { throw '.NET SDK not found, please install the .NET 10 SDK.' }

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
	Copy-Item -LiteralPath (Join-Path $Publish 'NetProfileNext.exe') -Destination $Dist -Force
	Write-Host "Program: $(Join-Path $Dist 'NetProfileNext.exe')" -ForegroundColor Green
}