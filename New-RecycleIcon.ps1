Add-Type -AssemblyName System.Drawing
$path = Join-Path $PSScriptRoot 'KJJG-Recycle.ico'
$stream = [IO.MemoryStream]::new()
$writer = [IO.BinaryWriter]::new($stream)
$sizes = 16,24,32,48,64,128,256
foreach($v in 0,1,$sizes.Count){$writer.Write([uint16]$v)}
$offset = 6+16*$sizes.Count
$frames = foreach($n in $sizes){
 $bmp = [Drawing.Bitmap]::new($n,$n)
 $g = [Drawing.Graphics]::FromImage($bmp)
 $g.SmoothingMode='AntiAlias'
 $g.ScaleTransform(($n/64.0),($n/64.0))
 $ink = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#742440'))
 $g.FillPolygon($ink,[Drawing.Point[]]@('11,20','53,20','49,58','15,58'))
 $g.FillRectangle($ink,7,11,50,6)
 $g.FillRectangle($ink,23,4,18,8)
 foreach($x in 21,30,39){$g.FillRectangle([Drawing.Brushes]::White,$x,26,4,24)}
 $png=[IO.MemoryStream]::new()
 $bmp.Save($png,[Drawing.Imaging.ImageFormat]::Png)
 $writer.Write([byte[]]@(($n%256),($n%256),0,0,1,0,32,0))
 $writer.Write([int]$png.Length)
 $writer.Write([int]$offset)
 $offset += $png.Length
 ,$png.ToArray()
 $png.Dispose()
 $ink.Dispose()
 $g.Dispose()
 $bmp.Dispose()
}
foreach($frame in $frames){$writer.Write([byte[]]$frame)}
[IO.File]::WriteAllBytes($path,$stream.ToArray())
$writer.Dispose()
$stream.Dispose()
