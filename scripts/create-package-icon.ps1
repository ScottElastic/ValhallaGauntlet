# Recreate the geometric arena emblem without external fonts or image assets.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$iconPath = Join-Path $PSScriptRoot '..\ValhallaGauntlet\Package\icon.png'
$bitmap = New-Object System.Drawing.Bitmap 256,256
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$gold = [System.Drawing.ColorTranslator]::FromHtml('#E8B95E')
$ink = [System.Drawing.ColorTranslator]::FromHtml('#101C29')
$stone = [System.Drawing.ColorTranslator]::FromHtml('#263D50')
$goldBrush = New-Object System.Drawing.SolidBrush $gold
$stoneBrush = New-Object System.Drawing.SolidBrush $stone
$goldPen = New-Object System.Drawing.Pen $gold,7
$bladePen = New-Object System.Drawing.Pen ([System.Drawing.ColorTranslator]::FromHtml('#D4E3E7')),9
$gripPen = New-Object System.Drawing.Pen $gold,8
$titleFont = New-Object System.Drawing.Font 'Arial',22,([System.Drawing.FontStyle]::Bold),([System.Drawing.GraphicsUnit]::Pixel)
$subFont = New-Object System.Drawing.Font 'Arial',19,([System.Drawing.FontStyle]::Bold),([System.Drawing.GraphicsUnit]::Pixel)
$center = New-Object System.Drawing.StringFormat
$center.Alignment = [System.Drawing.StringAlignment]::Center
try {
    $graphics.Clear($ink)
    $points = [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(96,19), [System.Drawing.PointF]::new(160,19),
        [System.Drawing.PointF]::new(200,59), [System.Drawing.PointF]::new(200,123),
        [System.Drawing.PointF]::new(160,163), [System.Drawing.PointF]::new(96,163),
        [System.Drawing.PointF]::new(56,123), [System.Drawing.PointF]::new(56,59)
    )
    $graphics.FillPolygon($stoneBrush,$points)
    $graphics.DrawPolygon($goldPen,$points)
    $graphics.DrawLine($bladePen,88,51,159,122)
    $graphics.DrawLine($bladePen,168,51,97,122)
    $graphics.DrawLine($gripPen,149,112,170,133)
    $graphics.DrawLine($gripPen,107,112,86,133)
    $graphics.DrawLine($gripPen,142,128,164,106)
    $graphics.DrawLine($gripPen,92,106,114,128)
    $graphics.DrawString('VALHALLA',$titleFont,$goldBrush,[System.Drawing.RectangleF]::new(0,179,256,30),$center)
    $graphics.DrawString('GAUNTLET',$subFont,$goldBrush,[System.Drawing.RectangleF]::new(0,210,256,27),$center)
    $bitmap.Save($iconPath,[System.Drawing.Imaging.ImageFormat]::Png)
} finally {
    $center.Dispose(); $titleFont.Dispose(); $subFont.Dispose()
    $goldBrush.Dispose(); $stoneBrush.Dispose(); $goldPen.Dispose(); $bladePen.Dispose(); $gripPen.Dispose()
    $graphics.Dispose(); $bitmap.Dispose()
}
