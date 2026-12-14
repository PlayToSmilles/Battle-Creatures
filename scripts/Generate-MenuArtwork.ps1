param([string]$OutputDirectory = (Join-Path $PSScriptRoot '../assets/ui/menu'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory)) | Out-Null
foreach ($name in @('background.png','buttons.png')) {
    if (Test-Path -LiteralPath (Join-Path $OutputDirectory $name)) { throw "Preserving existing menu artwork: $name" }
}
$bitmap = [Drawing.Bitmap]::new(480,270)
$gfx = [Drawing.Graphics]::FromImage($bitmap)
function Rect($x,$y,$w,$h,$r,$g,$b) {
    $brush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb($r,$g,$b))
    try { $gfx.FillRectangle($brush,[int]$x,[int]$y,[int]$w,[int]$h) } finally { $brush.Dispose() }
}
function Shape($points,$r,$g,$b) {
    $brush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb($r,$g,$b))
    try { $gfx.FillPolygon($brush,[Drawing.Point[]]@($points | ForEach-Object { [Drawing.Point]::new($_[0],$_[1]) })) } finally { $brush.Dispose() }
}
try {
    for($y=0;$y -lt 160;$y+=4) { $t=$y/160.0; Rect 0 $y 480 4 ([int](49+70*$t)) ([int](101+50*$t)) ([int](126+19*$t)) }
    # Original stepped clouds and layered hills; no external image or commercial sample.
    Rect 46 26 45 6 172 199 182; Rect 56 21 22 5 172 199 182
    Rect 366 49 55 5 156 187 177; Rect 379 44 25 5 156 187 177
    Shape @(@(0,137),@(0,114),@(34,106),@(62,86),@(97,115),@(143,79),@(189,118),@(237,96),@(285,114),@(338,69),@(386,111),@(423,94),@(480,116),@(480,160)) 70 119 126
    Shape @(@(0,177),@(0,151),@(41,128),@(87,144),@(131,121),@(184,145),@(240,132),@(288,150),@(349,115),@(397,130),@(444,119),@(480,141),@(480,185)) 61 117 104
    Shape @(@(0,270),@(0,180),@(64,157),@(137,181),@(206,161),@(293,171),@(379,145),@(480,178),@(480,270)) 67 119 77
    Shape @(@(148,270),@(175,235),@(208,211),@(232,189),@(245,172),@(258,172),@(252,194),@(247,215),@(266,243),@(303,270)) 89 153 161
    Shape @(@(183,270),@(198,238),@(223,213),@(244,190),@(249,174),@(253,174),@(248,194),@(237,218),@(235,244),@(251,270)) 126 184 174
    for($i=0;$i -lt 12;$i++) { $y=186+$i*7; Rect (239-($i%3)*6) $y (8+$i) 1 171 208 183 }
    Rect 0 238 136 32 41 81 57; Rect 365 232 115 38 41 81 57
    foreach($tree in @(@(24,114,1),@(75,164,1),@(421,141,1),@(462,109,1),@(8,192,2),@(445,210,2))) {
        $x=$tree[0];$y=$tree[1];$s=$tree[2]
        Rect ($x-2*$s) ($y+17*$s) (4*$s) (22*$s) 83 79 55
        Shape @(@($x,($y-8*$s)),@(($x-14*$s),($y+14*$s)),@(($x-9*$s),($y+14*$s)),@(($x-19*$s),($y+28*$s)),@(($x+19*$s),($y+28*$s)),@(($x+10*$s),($y+14*$s)),@(($x+14*$s),($y+14*$s))) 31 77 64
        Rect ($x-7*$s) ($y+11*$s) (8*$s) (3*$s) 58 114 76
    }
    for($i=0;$i -lt 45;$i++){ $x=($i*73+13)%480;$y=245+($i*11)%24; if($x -lt 142 -or $x -gt 330){Rect $x $y 2 2 108 153 92} }
    $bitmap.Save((Join-Path $OutputDirectory 'background.png'),[Drawing.Imaging.ImageFormat]::Png)
} finally {$gfx.Dispose();$bitmap.Dispose()}
$bitmap=[Drawing.Bitmap]::new(200,104);$gfx=[Drawing.Graphics]::FromImage($bitmap)
try {
    $edges=@(@(75,118,104),@(228,195,121),@(111,207,174),@(170,153,103))
    $fills=@(@(25,54,55),@(32,70,64),@(38,81,72),@(20,43,46))
    for($state=0;$state -lt 4;$state++){
        $e=$edges[$state];$f=$fills[$state];$y=$state*26
        Rect 0 $y 200 26 $e[0] $e[1] $e[2]
        Rect 2 ($y+2) 196 22 $f[0] $f[1] $f[2]
        Rect 4 ($y+23) 192 1 16 37 40
    }
    $bitmap.Save((Join-Path $OutputDirectory 'buttons.png'),[Drawing.Imaging.ImageFormat]::Png)
} finally {$gfx.Dispose();$bitmap.Dispose()}
