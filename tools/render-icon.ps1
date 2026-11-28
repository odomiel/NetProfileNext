# NetProfileNext - network profiles for Windows
# Copyright (C) 2026 Mirik
# Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
# SPDX-License-Identifier: GPL-3.0-or-later
# See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

# Renders the NetProfileNext icon from vector shapes (design grid 256 x 256) at every size Windows uses and writes
# src\NetProfileNext\Assets\NetProfileNext.ico (all entries PNG compressed, supported since Windows Vista).
# The single PNGs and preview.png (all sizes on light and dark background) go to -Out, by default a temp folder.
# Usage: powershell -ExecutionPolicy Bypass -File tools\render-icon.ps1
param([string]$Out = (Join-Path ([IO.Path]::GetTempPath()) 'NetProfileNext-icon'))
$Icon = Join-Path (Split-Path -Parent $PSScriptRoot) 'src\NetProfileNext\Assets\NetProfileNext.ico'
New-Item -ItemType Directory -Force -Path $Out | Out-Null
Add-Type -AssemblyName System.Drawing
$Sizes = 16, 20, 24, 32, 40, 48, 64, 96, 128, 256

function Color($hex, $alpha = 255) { $c = [Drawing.ColorTranslator]::FromHtml($hex); [Drawing.Color]::FromArgb($alpha, $c) }
function Brush($x1, $y1, $x2, $y2, $from, $to) {
    New-Object Drawing.Drawing2D.LinearGradientBrush((New-Object Drawing.PointF $x1, $y1), (New-Object Drawing.PointF $x2, $y2), (Color $from), (Color $to))
}
# Person: head circle and shoulders (rounded top), outlined in white to separate it from the shapes behind
function PersonPath($cx, $headY, $headR, $bodyTop, $bodyBottom, $bodyHalf) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $p.AddEllipse($cx - $headR, $headY - $headR, 2 * $headR, 2 * $headR)
    $body = New-Object Drawing.Drawing2D.GraphicsPath
    $r = $bodyHalf
    $body.AddArc($cx - $bodyHalf, $bodyTop, 2 * $r, 2 * $r * 0.9, 180, 180)
    $body.AddLine($cx + $bodyHalf, $bodyTop + $r * 0.9, $cx + $bodyHalf, $bodyBottom)
    $body.AddLine($cx + $bodyHalf, $bodyBottom, $cx - $bodyHalf, $bodyBottom)
    $body.CloseFigure()
    $p.AddPath($body, $false)
    $p
}

function Draw([Drawing.Graphics]$g, [int]$size) {
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingQuality = 'HighQuality'
    $g.ScaleTransform($size / 256.0, $size / 256.0)
    $small = $size -le 24
    # Strokes get relatively thicker at small sizes so they stay visible
    $k = if ($size -le 20) { 2.2 } elseif ($size -le 32) { 1.6 } elseif ($size -le 48) { 1.25 } else { 1.0 }

    # Globe
    $gx = 18; $gy = 10; $gd = 184
    $globe = New-Object Drawing.Drawing2D.GraphicsPath; $globe.AddEllipse($gx, $gy, $gd, $gd)
    $g.FillPath((Brush $gx $gy ($gx + $gd) ($gy + $gd) '#4FC3F7' '#1565C0'), $globe)
    # Meridians and latitudes, clipped to the globe
    $g.SetClip($globe)
    $line = New-Object Drawing.Pen((Color '#FFFFFF' 110), (5 * $k))
    $cx = $gx + $gd / 2; $cy = $gy + $gd / 2
    $g.DrawEllipse($line, $cx - 40, $gy, 80, $gd)
    if (-not $small) { $g.DrawEllipse($line, $cx - 78, $gy, 156, $gd) }
    $g.DrawLine($line, $gx, $cy, $gx + $gd, $cy)
    if (-not $small) {
        $g.DrawLine($line, $gx, $cy - 52, $gx + $gd, $cy - 52)
        $g.DrawLine($line, $gx, $cy + 52, $gx + $gd, $cy + 52)
    }
    $g.ResetClip()
    # Highlight at the top left
    $shine = New-Object Drawing.Drawing2D.GraphicsPath; $shine.AddEllipse($gx + 22, $gy + 14, 92, 58)
    $g.FillPath((New-Object Drawing.SolidBrush (Color '#FFFFFF' 45)), $shine)

    # Orbit ring around the globe (not at the smallest sizes, it would only blur them)
    if (-not $small) {
        $state = $g.Save()
        $g.TranslateTransform($cx, $cy); $g.RotateTransform(-28)
        $ring = New-Object Drawing.Pen((Color '#B3E5FC' 230), (9 * $k)); $ring.StartCap = 'Round'; $ring.EndCap = 'Round'
        $g.DrawArc($ring, -122, -50, 244, 100, 200, 250)
        $g.Restore($state)
    }

    # Two persons (the profiles) in front of the globe: green behind, orange in front
    $outline = New-Object Drawing.Pen((Color '#FFFFFF'), (10 * $k)); $outline.LineJoin = 'Round'
    $back = PersonPath 196 128 30 166 256 46
    $g.DrawPath($outline, $back)
    $g.FillPath((Brush 150 98 242 250 '#66BB6A' '#2E7D32'), $back)
    $front = PersonPath 128 152 36 196 256 56
    $g.DrawPath($outline, $front)
    $g.FillPath((Brush 72 116 184 256 '#FFB74D' '#EF6C00'), $front)
}

$pngs = @{}
foreach ($s in $Sizes) {
    $bmp = New-Object Drawing.Bitmap $s, $s, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp); $g.Clear([Drawing.Color]::Transparent); Draw $g $s; $g.Dispose()
    $file = Join-Path $Out "icon-$s.png"; $bmp.Save($file, [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    $pngs[$s] = [IO.File]::ReadAllBytes($file)
}

# ICO: header, directory, PNG images
$ms = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $ms
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$Sizes.Count)
$offset = 6 + 16 * $Sizes.Count
foreach ($s in $Sizes) {
    $d = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$d); $w.Write([byte]$d); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$s].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$s].Length
}
foreach ($s in $Sizes) { $w.Write($pngs[$s]) }
$w.Flush(); [IO.File]::WriteAllBytes($Icon, $ms.ToArray())

# Preview: every size at 1:1 on light and dark background
$sheet = New-Object Drawing.Bitmap 860, 620
$g = [Drawing.Graphics]::FromImage($sheet)
$g.FillRectangle((New-Object Drawing.SolidBrush (Color '#F3F3F3')), 0, 0, 860, 310)
$g.FillRectangle((New-Object Drawing.SolidBrush (Color '#202020')), 0, 310, 860, 310)
foreach ($row in 0, 1) {
    $x = 10
    foreach ($s in $Sizes) {
        $img = [Drawing.Image]::FromFile((Join-Path $Out "icon-$s.png"))
        $g.DrawImageUnscaled($img, $x, 20 + 310 * $row + (256 - $s)); $x += $s + 10; $img.Dispose()
    }
}
$sheet.Save((Join-Path $Out 'preview.png')); "${Icon}: $((Get-Item $Icon).Length) bytes, preview: $(Join-Path $Out 'preview.png')"
