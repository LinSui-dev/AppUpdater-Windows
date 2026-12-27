# Run with Windows PowerShell -STA. Draw each ICO size from the same vector paths.
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$directory = Join-Path $PSScriptRoot '..\src\Assets'
New-Item -ItemType Directory -Force -Path $directory | Out-Null
$frames = foreach ($side in 16,20,24,32,40,48,64,96,128,256) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $dc = $visual.RenderOpen()
    $dc.PushTransform([Windows.Media.ScaleTransform]::new($side/64,$side/64))
    $tile = [Windows.Media.LinearGradientBrush]::new([Windows.Media.Color]::FromRgb(50,140,255),[Windows.Media.Color]::FromRgb(35,54,186),65.0)
    $dc.DrawRoundedRectangle($tile,$null,[Windows.Rect]::new(1,1,62,62),15,15)
    $pen = [Windows.Media.Pen]::new([Windows.Media.Brushes]::White,6)
    $pen.StartLineCap = $pen.EndLineCap = [Windows.Media.PenLineCap]::Round
    $pen.LineJoin = [Windows.Media.PenLineJoin]::Round
    $dc.DrawGeometry($null,$pen.Clone(),[Windows.Media.Geometry]::Parse('M 13,32 A 19,19 0 0 0 51,32'))
    $pen.Brush = [Windows.Media.SolidColorBrush]::new([Windows.Media.Color]::FromRgb(86,239,221))
    $dc.DrawGeometry($null,$pen.Clone(),[Windows.Media.Geometry]::Parse('M 13,32 A 19,19 0 0 0 32,51'))
    $pen.Brush = [Windows.Media.Brushes]::White
    $dc.DrawGeometry($null,$pen.Clone(),[Windows.Media.Geometry]::Parse('M 32,37 L 32,13 M 21,24 L 32,13 L 43,24'))
    $dc.Pop()
    $dc.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($side,$side,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new()
    $encoder.Save($stream)
    [pscustomobject]@{Side=$side; Data=$stream.ToArray()}
    $stream.Dispose()
}
$writer = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $directory 'AppUpdater.ico')))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$frames.Count)
    $offset = 6 + 16*$frames.Count
    foreach ($frame in $frames) {
        $writer.Write([byte]($frame.Side % 256))
        $writer.Write([byte]($frame.Side % 256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([int]$frame.Data.Length)
        $writer.Write([int]$offset)
        $offset += $frame.Data.Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame.Data) }
} finally { $writer.Dispose() }
[IO.File]::WriteAllBytes((Join-Path $directory 'AppUpdater.png'),$frames[-1].Data)
