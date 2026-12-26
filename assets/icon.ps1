# Generate the original sun-over-ridges app icon from vector paths.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
function Get-Paint([string]$hex) {
    return [Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString($hex))
}
$visual=[Windows.Media.DrawingVisual]::new()
$dc=$visual.RenderOpen()
$bg=[Windows.Media.LinearGradientBrush]::new((Get-Paint '#6760FF').Color,(Get-Paint '#FFA48C').Color,76)
$dc.PushClip([Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(1,1,62,62),15,15))
$dc.DrawRectangle($bg,$null,[Windows.Rect]::new(0,0,64,64))
$dc.DrawEllipse((Get-Paint '#FFF6CC'),$null,[Windows.Point]::new(38,26),12,12)
$dc.DrawGeometry((Get-Paint '#504DCE'),$null,[Windows.Media.Geometry]::Parse('M0 28 C20 20 32 58 64 26 L64 64 H0Z'))
$dc.DrawGeometry((Get-Paint '#192976'),$null,[Windows.Media.Geometry]::Parse('M0 49 Q15 39 33 45 T64 36 V64 H0Z'))
$dc.Pop()
$dc.Close()
$ico=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\LumaDock.ico"))
$sizes=@(16,20,24,32,48,64,128,256)
$ico.Write([byte[]]@(0,0,1,0,$sizes.Count,0))
$offset=6+16*$sizes.Count
$images=@()
foreach($n in $sizes) {
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($n,$n,$n*1.5,$n*1.5,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $mem=[IO.MemoryStream]::new()
    $png.Save($mem)
    $images+=,$mem.ToArray()
    $ico.Write([byte[]]@(($n%256),($n%256),0,0,1,0,32,0))
    $ico.Write([int]$mem.Length)
    $ico.Write([int]$offset)
    $offset+=$mem.Length
    $mem.Dispose()
}
foreach($bytes in $images) { $ico.Write([byte[]]$bytes) }
$ico.Close()
