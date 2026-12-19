param([switch]$Test)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path "$framework\csc.exe")) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$output = -join ([char[]](0x7279, 0x857e, 0x897f, 0x5a05)) + '.exe'
$build = New-Item -ItemType Directory -Force -Path 'build'

# Package the portrait as a multi-resolution Windows icon.
Add-Type -AssemblyName System.Drawing
$atlas = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'assets\theresa.png'))
$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$ico = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $build.FullName 'pet.ico')))
try {
    $ico.Write([uint16]0)
    $ico.Write([uint16]1)
    $ico.Write([uint16]$sizes.Count)
    $offset = 6 + (16 * $sizes.Count)
    $bitmaps = foreach ($n in $sizes) {
        $bitmap = [Drawing.Bitmap]::new($n, $n)
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $buffer = [IO.MemoryStream]::new()
        try {
            $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
            $graphics.DrawImage($atlas, [Drawing.Rectangle]::new(0,0,$n,$n),
                [Drawing.Rectangle]::new(76,0,386,386), [Drawing.GraphicsUnit]::Pixel)
            $bitmap.Save($buffer, [Drawing.Imaging.ImageFormat]::Png)
            $ico.Write([byte]($n % 256))
            $ico.Write([byte]($n % 256))
            $ico.Write([uint16]0)
            $ico.Write([uint16]1)
            $ico.Write([uint16]32)
            $ico.Write([int]$buffer.Length)
            $ico.Write([int]$offset)
            $offset += $buffer.Length
            ,$buffer.ToArray()
        } finally {
            $buffer.Dispose()
            $graphics.Dispose()
            $bitmap.Dispose()
        }
    }
    foreach ($bytes in $bitmaps) { $ico.Write([byte[]]$bytes) }
} finally {
    $ico.Dispose()
    $atlas.Dispose()
}

$options = @('/nologo','/noconfig','/nostdlib+','/optimize+','/codepage:65001',
    '/win32manifest:src\app.manifest','/win32icon:build\pet.ico',
    '/resource:assets\theresa.png,theresa.png',
    '/resource:assets\theresa-motion.png,theresa-motion.png',
    '/resource:assets\walk.png,walk.png','/resource:assets\fall.png,fall.png',
    '/resource:src\Arc.xaml,Arc.xaml','/resource:src\Chat.xaml,Chat.xaml',
    '/resource:src\Menu.xaml,Menu.xaml')
foreach ($ref in 'mscorlib','System','System.Core','System.Xml','System.Xaml','System.Drawing','Microsoft.CSharp',
                 'System.Net.Http','System.IO.Compression','System.IO.Compression.FileSystem','System.Web.Extensions',
                 'System.Windows.Forms','WPF\WindowsBase','WPF\PresentationFramework','WPF\PresentationCore') {
    $options += "/reference:$framework\$ref.dll"
}
$sources = (Get-ChildItem src -Filter '*.cs').FullName
if ($Test) {
    & "$framework\csc.exe" @options /target:exe /out:build\Checks.exe /main:Theresa.Checks @sources tests\Checks.cs
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
    & "$build\Checks.exe"
    if ($LASTEXITCODE -ne 0) { throw 'Test failed.' }
} else {
    & "$framework\csc.exe" @options /target:winexe "/out:$output" @sources
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
    Get-Item -LiteralPath $output | Select-Object FullName,Length
}
