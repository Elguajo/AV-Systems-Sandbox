# Renders the AV Systems Sandbox logo (source of truth) into a multi-size Windows .ico and preview PNG.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File tools/generate_app_icon.ps1
# Original artwork for this project; colors follow Theme/Tokens.axaml (Primary, CableHdmi, CableControl).
param([string]$OutDir = (Join-Path $PSScriptRoot '..\src\AvSandbox\Assets\AppIcon'), [string]$PreviewDir)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-RoundedPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $path.AddArc($x, $y, $d, $d, 180, 90); $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure(); return $path
}
function Color([string]$hex) { return [System.Drawing.ColorTranslator]::FromHtml($hex) }

# Logo on a 256-unit grid: blue tile, white display, splitter topology (one source -> two outputs) on screen.
# Small sizes drop detail so the display silhouette stays legible.
function Render-Logo([int]$size) {
    $bitmap = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingQuality = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.ScaleTransform($size / 256.0, $size / 256.0)
    $small = $size -lt 40

    $tile = if ($small) { New-RoundedPath 8 8 240 240 52 } else { New-RoundedPath 16 16 224 224 52 }
    $tileBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.PointF(16, 16)), (New-Object System.Drawing.PointF(240, 240)), (Color '#3B82F6'), (Color '#1E40AF'))
    $g.FillPath($tileBrush, $tile)

    $white = New-Object System.Drawing.SolidBrush((Color '#FFFFFF'))
    if ($small) {
        $g.FillPath($white, (New-RoundedPath 40 52 176 124 18))
        $g.FillPath($white, (New-RoundedPath 84 188 88 22 11))
        $g.FillRectangle($white, 116, 170, 24, 24)
        $line = New-Object System.Drawing.Pen((Color '#087E8B'), 22); $line.StartCap = 'Round'; $line.EndCap = 'Round'
        $g.DrawLine($line, 76, 114, 180, 114)
    } else {
        $g.FillPath($white, (New-RoundedPath 48 56 160 108 16))
        $g.FillRectangle($white, 118, 160, 20, 24)
        $g.FillPath($white, (New-RoundedPath 86 182 84 16 8))

        $hdmi = New-Object System.Drawing.Pen((Color '#087E8B'), 7); $hdmi.LineJoin = 'Round'; $hdmi.StartCap = 'Round'; $hdmi.EndCap = 'Round'
        $g.DrawLine($hdmi, 78, 110, 124, 110)
        $g.DrawLines($hdmi, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF(124, 110)), (New-Object System.Drawing.PointF(150, 110)), (New-Object System.Drawing.PointF(150, 84)), (New-Object System.Drawing.PointF(178, 84))))
        $g.DrawLines($hdmi, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF(150, 110)), (New-Object System.Drawing.PointF(150, 136)), (New-Object System.Drawing.PointF(178, 136))))

        $teal = New-Object System.Drawing.SolidBrush((Color '#087E8B'))
        $blue = New-Object System.Drawing.SolidBrush((Color '#2563EB'))
        $g.FillEllipse($teal, 68, 100, 20, 20)        # source
        $g.FillPath($blue, (New-RoundedPath 112 98 24 24 6))  # splitter
        $g.FillEllipse($teal, 170, 76, 16, 16)        # output 1
        $g.FillEllipse($teal, 170, 128, 16, 16)       # output 2
    }
    $g.Dispose(); return $bitmap
}

function Get-PngBytes($bitmap) {
    $stream = New-Object System.IO.MemoryStream
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png); return , $stream.ToArray()
}

New-Item -ItemType Directory -Force $OutDir | Out-Null
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$images = foreach ($size in $sizes) { , (Get-PngBytes (Render-Logo $size)) }

# ICO container with PNG-compressed entries (supported by Windows Vista and later).
$ico = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter($ico)
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $edge = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $writer.Write([byte]$edge); $writer.Write([byte]$edge); $writer.Write([byte]0); $writer.Write([byte]0)
    $writer.Write([uint16]1); $writer.Write([uint16]32)
    $writer.Write([uint32]$images[$i].Length); $writer.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write([byte[]]$image) }
$writer.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $OutDir 'app.ico'), $ico.ToArray())
$preview = Render-Logo 512
$preview.Save((Join-Path $OutDir 'logo-512.png'), [System.Drawing.Imaging.ImageFormat]::Png)
if ($PreviewDir) {
    New-Item -ItemType Directory -Force $PreviewDir | Out-Null
    for ($i = 0; $i -lt $sizes.Count; $i++) { [System.IO.File]::WriteAllBytes((Join-Path $PreviewDir "app-$($sizes[$i]).png"), $images[$i]) }
}
Write-Output "Wrote app.ico ($($sizes -join ', ') px) and logo-512.png to $OutDir"
