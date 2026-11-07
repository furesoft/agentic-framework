<#
.SYNOPSIS
    Erzeugt das App-Icon (src/App/Assets/app.ico) für den Avalonia Agent Workspace.

.DESCRIPTION
    Zeichnet das Markenzeichen (verknotete Knoten = Agent + Werkzeuge) als
    mehrstufiges ICO mit PNG-Kodierung. Reproduzierbar ohne Design-Tool:
    einfach erneut ausführen, wenn sich Farben oder Proportionen ändern sollen.

    Beispiel:
        pwsh -File tools/New-AppIcon.ps1

.PARAMETER OutputPath
    Zielpfad der .ico-Datei. Standard: src/App/Assets/app.ico
#>
[CmdletBinding()]
param(
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

# $PSScriptRoot ist in Windows PowerShell 5.1 beim Auswerten von Parametervorgaben noch leer,
# deshalb wird der Standardpfad erst hier bestimmt.
if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $scriptDir = if ([string]::IsNullOrWhiteSpace($PSScriptRoot)) {
        Split-Path -Parent $MyInvocation.MyCommand.Path
    }
    else {
        $PSScriptRoot
    }
    $OutputPath = Join-Path $scriptDir '..\src\App\Assets\app.ico'
}

# Enthaltene Auflösungen (Windows skaliert für Fenster, Taskleiste, Explorer, Alt-Tab)
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256

$colorTop = [System.Drawing.Color]::FromArgb(255, 79, 70, 229)    # Indigo 600
$colorBottom = [System.Drawing.Color]::FromArgb(255, 139, 92, 246) # Violet 500
$colorMark = [System.Drawing.Color]::FromArgb(255, 255, 255, 255)

function New-RoundedRectPath {
    param([float]$X, [float]$Y, [float]$Width, [float]$Height, [float]$Radius)

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [float]($Radius * 2)
    $path.AddArc($X, $Y, $d, $d, 180, 90)
    $path.AddArc($X + $Width - $d, $Y, $d, $d, 270, 90)
    $path.AddArc($X + $Width - $d, $Y + $Height - $d, $d, $d, 0, 90)
    $path.AddArc($X, $Y + $Height - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconBitmap {
    param([int]$Size)

    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    # --- Grundplatte: abgerundetes Quadrat mit Verlauf ---
    $inset = [float]([Math]::Max(0.5, $Size * 0.015))
    $plateSize = [float]($Size - 2 * $inset)
    $radius = [float]($plateSize * 0.24)
    $plate = New-RoundedRectPath -X $inset -Y $inset -Width $plateSize -Height $plateSize -Radius $radius

    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF($inset, $inset)),
        (New-Object System.Drawing.PointF(($inset + $plateSize), ($inset + $plateSize))),
        $colorTop,
        $colorBottom)
    $g.FillPath($brush, $plate)
    $brush.Dispose()

    # --- Markenzeichen: zentraler Knoten mit drei Satelliten ---
    # Die Satelliten liegen bei -90/30/150 Grad: oben ein Knoten, unten zwei.
    # Dadurch liegt der Schwerpunkt der Bounding-Box um 0.25 * Orbit zu hoch,
    # was hier optisch ausgeglichen wird (sonst wirkt das Icon nach oben versetzt).
    $orbit = [float]($Size * 0.27)
    $center = [float]($Size / 2)
    $centerY = [float]($center + ($orbit * 0.25))
    $coreRadius = [float]([Math]::Max(1.15, $Size * 0.11))
    $satRadius = [float]([Math]::Max(0.85, $Size * 0.072))
    $penWidth = [float]([Math]::Max(1.0, $Size * 0.05))

    $angles = -90, 30, 150
    $satellites = foreach ($angle in $angles) {
        $rad = $angle * [Math]::PI / 180
        [System.Drawing.PointF]::new(
            [float]($center + $orbit * [Math]::Cos($rad)),
            [float]($centerY + $orbit * [Math]::Sin($rad)))
    }

    $pen = New-Object System.Drawing.Pen($colorMark, $penWidth)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    foreach ($sat in $satellites) {
        $g.DrawLine($pen, $center, $centerY, $sat.X, $sat.Y)
    }
    $pen.Dispose()

    $markBrush = New-Object System.Drawing.SolidBrush($colorMark)
    $g.FillEllipse($markBrush, ($center - $coreRadius), ($centerY - $coreRadius), ($coreRadius * 2), ($coreRadius * 2))
    foreach ($sat in $satellites) {
        $g.FillEllipse($markBrush, ($sat.X - $satRadius), ($sat.Y - $satRadius), ($satRadius * 2), ($satRadius * 2))
    }
    $markBrush.Dispose()
    $plate.Dispose()

    $g.Dispose()
    return $bmp
}

# --- Renders erzeugen und als PNG puffern ---
$frames = @()
foreach ($size in $sizes) {
    $bitmap = New-IconBitmap -Size $size
    $stream = New-Object System.IO.MemoryStream
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $frames += [pscustomobject]@{ Size = $size; Data = $stream.ToArray() }
    $stream.Dispose()
    $bitmap.Dispose()
}

# --- ICO-Container schreiben (PNG-kodierte Einträge, ab Windows Vista zulässig) ---
$resolvedOutput = [System.IO.Path]::GetFullPath($OutputPath)
$directory = Split-Path -Parent $resolvedOutput
if (-not (Test-Path $directory)) {
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
}

$fileStream = [System.IO.File]::Create($resolvedOutput)
$writer = New-Object System.IO.BinaryWriter($fileStream)
try {
    $writer.Write([UInt16]0)              # reserved
    $writer.Write([UInt16]1)              # type: icon
    $writer.Write([UInt16]$frames.Count)  # number of images

    $offset = 6 + (16 * $frames.Count)
    foreach ($frame in $frames) {
        $dimension = if ($frame.Size -ge 256) { 0 } else { $frame.Size }
        $writer.Write([Byte]$dimension)          # width  (0 = 256)
        $writer.Write([Byte]$dimension)          # height (0 = 256)
        $writer.Write([Byte]0)                   # palette size
        $writer.Write([Byte]0)                   # reserved
        $writer.Write([UInt16]1)                 # color planes
        $writer.Write([UInt16]32)                # bits per pixel
        $writer.Write([UInt32]$frame.Data.Length)
        $writer.Write([UInt32]$offset)
        $offset += $frame.Data.Length
    }

    foreach ($frame in $frames) {
        $writer.Write($frame.Data)
    }
}
finally {
    $writer.Dispose()
    $fileStream.Dispose()
}

Write-Host ("Icon geschrieben: {0} ({1} Auflösungen, {2:N1} KB)" -f `
    $resolvedOutput, $frames.Count, ((Get-Item $resolvedOutput).Length / 1KB))
