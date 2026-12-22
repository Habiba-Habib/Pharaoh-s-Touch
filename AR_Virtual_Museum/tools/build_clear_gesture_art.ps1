Add-Type -AssemblyName System.Drawing
$directory = Join-Path $PSScriptRoot '..\unity_museum\Virtual_Museum\Assets\Resources\GestureGuide'
$outline = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(92, 51, 39), 3)
$outline.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$skin = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(231, 163, 115))
$nail = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(250, 199, 168))
$accent = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(65, 205, 191))
function Draw-HandShape($graphics, $points) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddBezier([single]$points[0], [single]$points[1], [single]$points[2], [single]$points[3], [single]$points[4], [single]$points[5], [single]$points[6], [single]$points[7])
    for ($i = 8; $i -lt $points.Count; $i += 6) {
        $path.AddBezier($path.GetLastPoint(), [System.Drawing.PointF]::new($points[$i],$points[$i+1]), [System.Drawing.PointF]::new($points[$i+2],$points[$i+3]), [System.Drawing.PointF]::new($points[$i+4],$points[$i+5]))
    }
    $path.CloseFigure()
    $graphics.FillPath($skin, $path)
    $graphics.DrawPath($outline, $path)
    $path.Dispose()
}
function Draw-RoundDigit($graphics, $x, $y, $w, $h, $showNail) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $r = [Math]::Min($w, 20)
    $path.AddArc($x,$y,$r,$r,180,90)
    $path.AddArc(($x+$w-$r),$y,$r,$r,270,90)
    $path.AddArc(($x+$w-$r),($y+$h-$r),$r,$r,0,90)
    $path.AddArc($x,($y+$h-$r),$r,$r,90,90)
    $path.CloseFigure()
    $graphics.FillPath($skin,$path)
    $graphics.DrawPath($outline,$path)
    if ($showNail) {
        $graphics.FillEllipse($nail, [single]($x+7), [single]($y+$h-20), [single]($w-14), [single]12)
    }
    $path.Dispose()
}
foreach ($pose in @('pinch','up','down','fist')) {
    foreach ($view in @('front','side')) {
        $bitmap = [System.Drawing.Bitmap]::new(720,840)
        $g = [System.Drawing.Graphics]::FromImage($bitmap)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.ScaleTransform(2,2)
        if ($pose -eq 'down') {
            $g.TranslateTransform(360,420)
            $g.RotateTransform(180)
        }
        if ($pose -eq 'pinch') {
            if ($view -eq 'front') {
                foreach ($x in @(177,209,239)) { Draw-RoundDigit $g $x (100 + ($x-177)) 30 100 $false }
                Draw-HandShape $g @(120,400,120,350,82,303,86,243,91,205,120,174,165,185,220,193,247,241,220,292,193,330,187,360,192,400)
                Draw-HandShape $g @(127,224,129,181,158,151,151,111,148,91,130,89,113,106,96,123,86,109,103,87,132,48,173,58,183,97,195,140,161,183,155,223)
                Draw-HandShape $g @(101,281,71,255,52,229,56,195,59,162,78,129,102,106,112,96,125,98,130,109,134,120,119,130,110,146,97,172,104,200,140,236)
                $g.FillEllipse($accent,111,100,10,10)
            } else {
                Draw-HandShape $g @(120,400,116,350,88,311,94,252,98,201,119,157,163,126,196,100,232,118,252,149,270,174,276,194,258,203,244,211,227,191,209,164,190,150,165,185,155,239,178,222,212,206,241,203,264,199,273,222,251,238,203,263,173,302,187,400)
                $g.FillEllipse($accent,250,194,10,10)
            }
        } else {
            Draw-HandShape $g @(120,400,118,351,85,314,83,262,82,205,110,165,159,151,211,139,260,166,265,222,273,280,222,322,194,350,187,369,191,384,191,400)
            if ($view -eq 'front') {
                foreach ($digit in @(@(99,151,40,79),@(138,141,40,81),@(177,146,39,78),@(215,158,34,70))) {
                    Draw-RoundDigit $g $digit[0] $digit[1] $digit[2] $digit[3] $true
                }
            } else {
                foreach ($y in @(156,185,215)) { Draw-RoundDigit $g 146 $y 95 36 $true }
            }
            if ($pose -eq 'fist') {
                Draw-HandShape $g @(88,242,98,219,125,204,151,202,182,201,214,208,233,222,249,235,239,254,221,254,196,253,166,240,145,245,120,254,101,257,88,242)
            } else {
                Draw-HandShape $g @(94,250,77,224,70,196,72,164,73,135,81,103,78,76,76,50,87,32,105,33,125,34,132,52,129,76,125,110,126,136,138,161,152,188,135,229,113,250)
                $g.FillEllipse($nail,88,39,29,26)
            }
        }
        $g.Dispose()
        $small = [System.Drawing.Bitmap]::new($bitmap, [System.Drawing.Size]::new(360,420))
        $small.Save((Join-Path $directory ($pose + '_' + $view + '.png')), [System.Drawing.Imaging.ImageFormat]::Png)
        $small.Dispose()
        $bitmap.Dispose()
    }
}
$outline.Dispose()
$skin.Dispose()
$nail.Dispose()
$accent.Dispose()
