<#
.SYNOPSIS
	Creates the MSIX package (Windows app) of Net Profiles mod.
.DESCRIPTION
	Requires MakeAppx.exe and SignTool.exe of the Windows SDK (or of the NuGet package Microsoft.Windows.SDK.BuildTools,
	which is downloaded when the WinUI version is built) and the program files built by build.cmd (folder dist).
	The WinUI version is packaged by WinUI\build-winui.cmd with the parameters -Dist, -Output, -Manifest, -Executable,
	-Icon, -Architecture and -ResourceIndex.
	The package is signed with a self-signed certificate "CN=Net Profiles mod", which is created in the certificate
	store of the current user if it doesn't exist. Its public part is exported next to the package
	(NetProfilesMod.cer); install-msix.ps1 trusts it and installs the package.
	Use -CertificateThumbprint to sign with an other certificate (its subject has to match -Publisher).
#>
param(
	[string]$Root = (Split-Path -Parent $PSScriptRoot),
	[string]$Publisher = 'CN=Net Profiles mod',
	[string]$CertificateThumbprint = '',
	[string]$Dist = (Join-Path $Root 'dist'),
	[string]$Output = (Join-Path $Root 'dist-msix'),
	[string]$Manifest = (Join-Path $PSScriptRoot 'AppxManifest.xml'),
	[string]$Executable = 'Net Profiles mod.exe',
	[string]$Icon = (Join-Path $Root 'Net Profiles mod\icons\netprofiles4.ico'),
	[string]$Architecture = 'neutral',
	# Resource index of an unpackaged WinUI app, a packaged app loads it as resources.pri
	[string]$ResourceIndex = ''
)

$ErrorActionPreference = 'Stop'
$Staging = Join-Path $Output 'package'
$Exe = Join-Path $Dist $Executable

if (-not (Test-Path -LiteralPath $Exe)) { throw "Program files not found, run build.cmd first ($Dist)." }

# Windows SDK tools (newest version of the Windows SDK or of the NuGet package Microsoft.Windows.SDK.BuildTools)
$SdkFolders = @((Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'),
	(Join-Path $env:USERPROFILE '.nuget\packages\microsoft.windows.sdk.buildtools'))
function Find-SdkTool([string]$Name) {
	Get-ChildItem -Path $SdkFolders -Filter $Name -Recurse -ErrorAction SilentlyContinue |
		Where-Object { $_.Directory.Name -eq 'x64' -and $_.Directory.Parent.Name -match '^\d+(\.\d+){3}$' } |
		Sort-Object { [Version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1
}
$MakeAppx = Find-SdkTool 'makeappx.exe'
$SignTool = Find-SdkTool 'signtool.exe'
if (-not $MakeAppx -or -not $SignTool) { throw 'MakeAppx.exe/SignTool.exe not found, please install the Windows SDK.' }

# Package version from the file version of the program (MSIX requires 4 numbers)
$FileVersion = [Version](Get-Item -LiteralPath $Exe).VersionInfo.FileVersion
$Version = '{0}.{1}.{2}.0' -f $FileVersion.Major, $FileVersion.Minor, [Math]::Max($FileVersion.Build, 0)

Write-Host "-> Preparing package content (version $Version)" -ForegroundColor Cyan
if (Test-Path -LiteralPath $Output) { Remove-Item -LiteralPath $Output -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Staging | Out-Null
Get-ChildItem -LiteralPath $Dist | Where-Object { $_.Extension -notin @('.ps1', '.cmd', '.pdb') -and $_.Name -ne 'Service.exe' } |
	Copy-Item -Destination $Staging -Recurse -Force
if ($ResourceIndex) { Copy-Item -LiteralPath (Join-Path $Dist $ResourceIndex) -Destination (Join-Path $Staging 'resources.pri') -Force }
$ManifestText = Get-Content -LiteralPath $Manifest -Raw -Encoding UTF8
$ManifestText = $ManifestText.Replace('$VERSION$', $Version).Replace('$ARCH$', $Architecture).Replace('$PUBLISHER$', [Security.SecurityElement]::Escape($Publisher))
[IO.File]::WriteAllText((Join-Path $Staging 'AppxManifest.xml'), $ManifestText, (New-Object Text.UTF8Encoding($false)))
$PackageName = ([xml]$ManifestText).Package.Identity.Name

Write-Host '-> Creating the tile images' -ForegroundColor Cyan
Add-Type -AssemblyName System.Drawing
$Assets = Join-Path $Staging 'Assets'
New-Item -ItemType Directory -Force -Path $Assets | Out-Null
$Source = (New-Object System.Drawing.Icon($Icon, 256, 256)).ToBitmap()
function New-Asset([string]$Name, [int]$Width, [int]$Height, [int]$IconSize) {
	$Bitmap = New-Object System.Drawing.Bitmap($Width, $Height)
	$Graphics = [System.Drawing.Graphics]::FromImage($Bitmap)
	$Graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
	$Graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
	$Graphics.Clear([System.Drawing.Color]::Transparent)
	$Graphics.DrawImage($Source, [int](($Width - $IconSize) / 2), [int](($Height - $IconSize) / 2), $IconSize, $IconSize)
	$Graphics.Dispose()
	$Bitmap.Save((Join-Path $Assets $Name), [System.Drawing.Imaging.ImageFormat]::Png)
	$Bitmap.Dispose()
}
New-Asset 'Square44x44Logo.png' 44 44 44
New-Asset 'Square44x44Logo.targetsize-48_altform-unplated.png' 48 48 48
New-Asset 'Square150x150Logo.png' 150 150 96
New-Asset 'Wide310x150Logo.png' 310 150 96
New-Asset 'StoreLogo.png' 50 50 48

Write-Host '-> Creating the package' -ForegroundColor Cyan
$Package = Join-Path $Output ('{0}_{1}_{2}.msix' -f $PackageName, $Version, $Architecture)
& $MakeAppx.FullName pack /o /d $Staging /p $Package | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'MakeAppx failed.' }

Write-Host '-> Signing the package' -ForegroundColor Cyan
if ($CertificateThumbprint) {
	$Certificate = Get-Item -Path ('Cert:\CurrentUser\My\' + $CertificateThumbprint)
} else {
	$Certificate = Get-ChildItem -Path Cert:\CurrentUser\My -CodeSigningCert |
		Where-Object { $_.Subject -eq $Publisher -and $_.NotAfter -gt (Get-Date) } | Select-Object -First 1
	if (-not $Certificate) {
		$Certificate = New-SelfSignedCertificate -Type Custom -Subject $Publisher -KeyUsage DigitalSignature `
			-FriendlyName 'Net Profiles mod package signing' -CertStoreLocation Cert:\CurrentUser\My `
			-NotAfter (Get-Date).AddYears(5) `
			-TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
	}
}
& $SignTool.FullName sign /fd SHA256 /sha1 $Certificate.Thumbprint /s My $Package | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'SignTool failed.' }
Export-Certificate -Cert $Certificate -FilePath (Join-Path $Output 'NetProfilesMod.cer') | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install-msix.ps1') -Destination $Output
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install-msix.cmd') -Destination $Output
Remove-Item -LiteralPath $Staging -Recurse -Force

Write-Host ''
Write-Host "Package created: $Package" -ForegroundColor Green
Write-Host 'To install run install-msix.cmd in this folder.'
