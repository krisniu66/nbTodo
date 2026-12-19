$ErrorActionPreference = 'Stop'
$srcDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outExe = Join-Path (Split-Path -Parent $srcDir) 'nbTodo.exe'
$icoPath = Join-Path $srcDir 'app.ico'
$manifestPath = Join-Path $srcDir 'app.manifest'

# 1. Generate crisp multi-resolution app.ico (16, 32, 48, 256 PNG-in-ICO)
Add-Type -AssemblyName System.Drawing

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [float]($size * 0.06)
    $w = [float]($size - $pad * 2)
    $radius = [float]($size * 0.24)
    $rectPath = New-RoundedRectPath $pad $pad $w $w $radius

    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(0, 0)),
        (New-Object System.Drawing.PointF(0, $size)),
        [System.Drawing.Color]::FromArgb(255, 28, 146, 255),
        [System.Drawing.Color]::FromArgb(255, 0, 122, 255)
    )
    $g.FillPath($grad, $rectPath)

    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, [float]($size * 0.13))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    $pts = @(
        (New-Object System.Drawing.PointF([float]($size * 0.27), [float]($size * 0.52))),
        (New-Object System.Drawing.PointF([float]($size * 0.44), [float]($size * 0.69))),
        (New-Object System.Drawing.PointF([float]($size * 0.75), [float]($size * 0.34)))
    )
    $g.DrawLines($pen, $pts)

    $pen.Dispose(); $grad.Dispose(); $rectPath.Dispose(); $g.Dispose()
    return $bmp
}

function Convert-BitmapToIcoEntry([System.Drawing.Bitmap]$bmp, [bool]$asPng) {
    $ms = New-Object System.IO.MemoryStream
    if ($asPng) {
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $bytes = $ms.ToArray()
        $ms.Dispose()
        return $bytes
    }

    $sz = $bmp.Width
    $bw = New-Object System.IO.BinaryWriter($ms)
    $xorSize = $sz * $sz * 4
    $andStride = [int]([math]::Floor(($sz + 31) / 32) * 4)
    $andSize = $andStride * $sz

    # BITMAPINFOHEADER (40 bytes)
    $bw.Write([UInt32]40)
    $bw.Write([Int32]$sz)
    $bw.Write([Int32]($sz * 2))
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]0)
    $bw.Write([UInt32]($xorSize + $andSize))
    $bw.Write([Int32]0)
    $bw.Write([Int32]0)
    $bw.Write([UInt32]0)
    $bw.Write([UInt32]0)

    # Bottom-up BGRA pixels
    for ($y = $sz - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $sz; $x++) {
            $c = $bmp.GetPixel($x, $y)
            $bw.Write([Byte]$c.B)
            $bw.Write([Byte]$c.G)
            $bw.Write([Byte]$c.R)
            $bw.Write([Byte]$c.A)
        }
    }
    # AND mask (0 for opaque/alpha pixels, 1 for fully transparent)
    for ($y = $sz - 1; $y -ge 0; $y--) {
        $rowBytes = New-Object byte[] $andStride
        for ($x = 0; $x -lt $sz; $x++) {
            if ($bmp.GetPixel($x, $y).A -eq 0) {
                $byteIdx = [int][math]::Floor($x / 8)
                $bitIdx = 7 - ($x % 8)
                $rowBytes[$byteIdx] = $rowBytes[$byteIdx] -bor (1 -shl $bitIdx)
            }
        }
        $bw.Write($rowBytes)
    }

    $bw.Flush()
    $bytes = $ms.ToArray()
    $bw.Dispose(); $ms.Dispose()
    return $bytes
}

$sizes = @(16, 32, 48, 64, 128)
$pngList = @()
foreach ($sz in $sizes) {
    $bmp = Render-IconBitmap $sz
    $pngList += , (Convert-BitmapToIcoEntry $bmp $false)
    $bmp.Dispose()
}

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
# ICONDIR header
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$sizes.Count)

$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $b = $pngList[$i]
    $bw.Write([Byte]($(if ($sz -eq 256) { 0 } else { $sz })))
    $bw.Write([Byte]($(if ($sz -eq 256) { 0 } else { $sz })))
    $bw.Write([Byte]0)
    $bw.Write([Byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$b.Length)
    $bw.Write([UInt32]$offset)
    $offset += $b.Length
}
foreach ($b in $pngList) { $bw.Write([byte[]]$b) }
$bw.Flush(); $bw.Dispose(); $fs.Dispose()

# 2. Compile single-file native WPF executable
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'

$argsList = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/utf8output',
    '/codepage:65001',
    "/win32icon:$icoPath",
    "/win32manifest:$manifestPath",
    "/out:$outExe",
    "/r:$fw\WPF\PresentationFramework.dll",
    "/r:$fw\WPF\PresentationCore.dll",
    "/r:$fw\WPF\WindowsBase.dll",
    "/r:$fw\System.Xaml.dll",
    "/r:$fw\System.Web.Extensions.dll",
    "/r:$fw\System.Windows.Forms.dll",
    "/r:$fw\System.Drawing.dll",
    (Join-Path $srcDir 'L10n.cs'),
    (Join-Path $srcDir 'Models.cs'),
    (Join-Path $srcDir 'ThemeManager.cs'),
    (Join-Path $srcDir 'MainWindow.cs'),
    (Join-Path $srcDir 'Program.cs')
)

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe compilation failed with exit code $LASTEXITCODE"
}

$fi = Get-Item $outExe
Write-Output ("Build succeeded: {0} ({1:N1} KB)" -f $fi.FullName, ($fi.Length / 1KB))
