Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$assets = Join-Path $root 'src\SnapSave\Assets'
$docs = Join-Path $root 'docs'
New-Item -ItemType Directory -Force -Path $assets | Out-Null
New-Item -ItemType Directory -Force -Path $docs | Out-Null

# ---------- Icon 256x256 ----------
$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias

# rounded square background with gradient
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 56
$path.AddArc(0, 0, $r, $r, 180, 90)
$path.AddArc($size - $r, 0, $r, $r, 270, 90)
$path.AddArc($size - $r, $size - $r, $r, $r, 0, 90)
$path.AddArc(0, $size - $r, $r, $r, 90, 90)
$path.CloseFigure()
$rect = New-Object System.Drawing.Rectangle(0, 0, $size, $size)
$brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(255,139,92,246), [System.Drawing.Color]::FromArgb(255,99,102,241), 45)
$g.FillPath($brush, $path)

# camera glyph (white)
$white = [System.Drawing.Brushes]::White
$midPurple = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255,110,86,244))

# viewfinder bump
$bump = New-Object System.Drawing.Rectangle(100, 62, 56, 30)
$g.FillRectangle($white, $bump)

# body (rounded rect path)
$body = New-Object System.Drawing.Rectangle(38, 84, 180, 120)
$pathBody = New-Object System.Drawing.Drawing2D.GraphicsPath
$rb = 24
$pathBody.AddArc($body.X, $body.Y, $rb, $rb, 180, 90)
$pathBody.AddArc($body.Right - $rb, $body.Y, $rb, $rb, 270, 90)
$pathBody.AddArc($body.Right - $rb, $body.Bottom - $rb, $rb, $rb, 0, 90)
$pathBody.AddArc($body.X, $body.Bottom - $rb, $rb, $rb, 90, 90)
$pathBody.CloseFigure()
$g.FillPath($white, $pathBody)

# lens: purple circle + white highlight
$lens = New-Object System.Drawing.RectangleF(88, 104, 80, 80)
$g.FillEllipse($midPurple, $lens)
$inner = New-Object System.Drawing.RectangleF(104, 120, 48, 48)
$g.FillEllipse($white, $inner)
$shine = New-Object System.Drawing.RectangleF(112, 128, 14, 14)
$g.FillEllipse($midPurple, $shine)

$g.Dispose()

# save png + ico
$pngPath = Join-Path $assets 'snap.png'
$bmp.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$hicon = $bmp.GetHicon()
$icon = [System.Drawing.Icon]::FromHandle($hicon)
$icoPath = Join-Path $assets 'snap.ico'
$fs = [System.IO.File]::Create($icoPath)
$icon.Save($fs)
$fs.Close()
$bmp.Dispose()
Write-Host "Icon saved: $icoPath"

# ---------- README banner 1280x420 ----------
$bw = 1280; $bh = 420
$banner = New-Object System.Drawing.Bitmap($bw, $bh)
$gb = [System.Drawing.Graphics]::FromImage($banner)
$gb.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$gb.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias

# dark background
$gb.Clear([System.Drawing.Color]::FromArgb(255,20,22,31))

# subtle glow circles
$glow1 = New-Object System.Drawing.Drawing2D.GraphicsPath
$glow1.AddEllipse(-150, -150, 500, 500)
$b1 = New-Object System.Drawing.Drawing2D.PathGradientBrush($glow1)
$b1.CenterColor = [System.Drawing.Color]::FromArgb(60,139,92,246)
$b1.SurroundColors = [System.Drawing.Color[]]@([System.Drawing.Color]::FromArgb(0,139,92,246))
$gb.FillPath($b1, $glow1)

$glow2 = New-Object System.Drawing.Drawing2D.GraphicsPath
$glow2.AddEllipse($bw - 350, $bh - 350, 500, 500)
$b2 = New-Object System.Drawing.Drawing2D.PathGradientBrush($glow2)
$b2.CenterColor = [System.Drawing.Color]::FromArgb(60,99,102,241)
$b2.SurroundColors = [System.Drawing.Color[]]@([System.Drawing.Color]::FromArgb(0,99,102,241))
$gb.FillPath($b2, $glow2)

# icon replica
$isize = 96
$ipath = New-Object System.Drawing.Drawing2D.GraphicsPath
$ir = 22
$ipath.AddArc(80, 120, $ir, $ir, 180, 90)
$ipath.AddArc(80 + $isize - $ir, 120, $ir, $ir, 270, 90)
$ipath.AddArc(80 + $isize - $ir, 120 + $isize - $ir, $ir, $ir, 0, 90)
$ipath.AddArc(80, 120 + $isize - $ir, $ir, $ir, 90, 90)
$ipath.CloseFigure()
$irect = New-Object System.Drawing.Rectangle(80, 120, $isize, $isize)
$ibrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($irect, [System.Drawing.Color]::FromArgb(255,139,92,246), [System.Drawing.Color]::FromArgb(255,99,102,241), 45)
$gb.FillPath($ibrush, $ipath)

# small camera in banner icon
$gb.FillRectangle([System.Drawing.Brushes]::White, 108, 148, 40, 8)
$gb.FillRectangle([System.Drawing.Brushes]::White, 96, 156, 64, 44)
$gb.FillEllipse($midPurple, 112, 162, 32, 32)
$gb.FillEllipse([System.Drawing.Brushes]::White, 120, 170, 16, 16)

# title
$titleFont = New-Object System.Drawing.Font('Segoe UI Semibold', 72)
$titleRect = New-Object System.Drawing.Rectangle(210, 110, 1000, 110)
$tb = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$gb.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
$gb.DrawString('SnapSave', $titleFont, $tb, 210, 115)

# subtitle
$subFont = New-Object System.Drawing.Font('Segoe UI', 24)
$subBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255,136,144,168))
$gb.DrawString('Automatic screenshots for Windows 11 - one hotkey away', $subFont, $subBrush, 216, 235)

# accent underline
$ulRect = New-Object System.Drawing.Rectangle(216, 290, 220, 5)
$ubrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($ulRect, [System.Drawing.Color]::FromArgb(255,139,92,246), [System.Drawing.Color]::FromArgb(255,99,102,241), 0)
$gb.FillRectangle($ubrush, $ulRect)

$gb.Dispose()
$bannerPath = Join-Path $docs 'banner.png'
$banner.Save($bannerPath, [System.Drawing.Imaging.ImageFormat]::Png)
$banner.Dispose()
Write-Host "Banner saved: $bannerPath"