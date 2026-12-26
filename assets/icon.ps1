# Rebuild the multiresolution icon with Windows Presentation Foundation.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
function Get-Paint([string]$hex) {
    return [Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString($hex))
}
function New-Gradient([string]$top,[string]$bottom,[double]$angle) {
    return [Windows.Media.LinearGradientBrush]::new((Get-Paint $top).Color,(Get-Paint $bottom).Color,$angle)
}
function New-SailMark([bool]$small) {
    $visual=[Windows.Media.DrawingVisual]::new()
    $dc=$visual.RenderOpen()
    $square=[Windows.Rect]::new(0,0,64,64)
    $dc.PushClip([Windows.Media.RectangleGeometry]::new($square,15,15))
    $sky=New-Gradient '#1588FF' '#102288' 70
    $sky.GradientStops.Add([Windows.Media.GradientStop]::new((Get-Paint '#174CE6').Color,.55))
    $dc.DrawRectangle($sky,$null,$square)
    if ($small) {
        # Wider gaps and a larger sun for the notification area.
        $dc.DrawEllipse((Get-Paint '#FFDC52'),$null,[Windows.Point]::new(47,17),10,10)
        $main='M32,7 Q14,21 7,44 Q18,39 30,39 Z'
        $jib='M35,24 Q44,33 53,42 Q44,41 35,39 Z'
        $sea='M7,49 C26,38 38,53 58,46 Q42,64 7,49 Z'
    } else {
        $dc.DrawEllipse((Get-Paint '#2C9EEB'),$null,[Windows.Point]::new(10,-10),32,32)
        $dc.DrawEllipse((New-Gradient '#FFF58C' '#FFAB2D' 75),$null,[Windows.Point]::new(46,17.2),8.6,8.6)
        $main='M32,8 Q33.9,6.1 33.6,9.3 L29.2,39.6 Q17,39.4 9.6,43 Q7.3,44.1 8.1,41.7 Q14.8,22.5 32,8 Z'
        $jib='M35.5,21 Q35.9,19 37,21.3 Q42.6,33.3 53.8,41 Q55.5,42.7 53.1,42.5 C44,43 40,41 33.1,40 Z'
        $sea='M7,49 Q15,43 29,44 C40,45 43,49 56,46 Q58.8,45 57,47 Q41,63 21,53 Q13,49 7,49 Z'
    }
    $dc.DrawGeometry((New-Gradient '#FFFFFF' '#E6F8FF' 105),$null,[Windows.Media.Geometry]::Parse($main))
    $dc.DrawGeometry((New-Gradient '#B5F7FF' '#67CFFF' 120),$null,[Windows.Media.Geometry]::Parse($jib))
    $dc.DrawGeometry((New-Gradient '#A7FDFF' '#2EE5D4' 20),$null,[Windows.Media.Geometry]::Parse($sea))
    $dc.Pop()
    $dc.Close()
    return $visual
}
$ico=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\NitSail.ico"))
$sizes=@(16,20,24,28,32,40,48,64,96,128,256)
$ico.Write([byte[]]@(0,0,1,0,$sizes.Count,0))
$offset=6+16*$sizes.Count
$images=@()
foreach($n in $sizes) {
    $visual=New-SailMark ($n -le 24)
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($n,$n,$n*1.5,$n*1.5,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $mem=[IO.MemoryStream]::new()
    $png.Save($mem)
    if($n -eq 256) { [IO.File]::WriteAllBytes("$PSScriptRoot\NitSail.png",$mem.ToArray()) }
    $images+=,$mem.ToArray()
    $ico.Write([byte[]]@(($n%256),($n%256),0,0,1,0,32,0))
    $ico.Write([int]$mem.Length)
    $ico.Write([int]$offset)
    $offset+=$mem.Length
    $mem.Dispose()
}
foreach($bytes in $images) { $ico.Write([byte[]]$bytes) }
$ico.Close()
