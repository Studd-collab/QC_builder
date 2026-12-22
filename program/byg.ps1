# Bygger "QC Chart Builder.exe" ud fra appens index.html. Kræver kun det, der følger med Windows.
# Kør: powershell -ExecutionPolicy Bypass -File program\byg.ps1
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot; $src = "$root\kilde"; $lib = "$root\webview2"; $out = "$root\QC Chart Builder"
$app = Join-Path (Split-Path $root) 'index.html'
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('qcbyg-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $tmp | Out-Null
try {
    # --- appen: samme fil som på claude.ai, men uden netadresser og med tekster, der passer til programmet
    $utf8 = New-Object Text.UTF8Encoding($false)
    $html = [IO.File]::ReadAllText($app, $utf8)
    $html = [regex]::Replace($html, '(?m)^<link [^>]*href="https?://[^>]*>\r?\n', '')
    if ($html -match '<(link|script|img|iframe)\b[^>]*\b(src|href)="?(https?:)?//') { throw "Appen henter noget fra nettet, som programmet ikke kan bruge: $($Matches[0])" }
    foreach ($t in ([IO.File]::ReadAllText("$src\tilpasninger.json", $utf8) | ConvertFrom-Json)) {
        $n = ($html.Length - $html.Replace($t.fra, '').Length) / $t.fra.Length
        if ($n -ne 1) { throw "Teksten findes $n gange i index.html, men skulle findes 1 gang. Ret kilde\tilpasninger.json: $($t.fra)" }
        $html = $html.Replace($t.fra, $t.til)
    }
    [IO.File]::WriteAllText("$tmp\app.html", $html, $utf8)

    # --- hvilken udgave af appen er programmet bygget fra
    $git = "$env:ProgramFiles\Git\cmd\git.exe"; $ver = ''
    if (Test-Path $git) {
        $ver = & $git -C $root log -1 --format=%h -- $app
        if (& $git -C $root status --porcelain -- $app) { $ver += ' med ændringer' }
    }
    [IO.File]::WriteAllText("$tmp\version.txt", "$ver ($(Get-Date -Format 'dd-MM-yyyy'))".Trim(), $utf8)

    # --- ikonet, tegnet som appens logo
    Add-Type -AssemblyName System.Drawing
    $png = foreach ($s in 16, 24, 32, 48, 64, 256) {
        $b = New-Object Drawing.Bitmap $s, $s; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'
        $k = $s / 16.0; $g.ScaleTransform($k, $k)
        $p = New-Object Drawing.Drawing2D.GraphicsPath
        $p.AddArc(0.5, 0.5, 6, 6, 180, 90); $p.AddArc(9.5, 0.5, 6, 6, 270, 90); $p.AddArc(9.5, 9.5, 6, 6, 0, 90); $p.AddArc(0.5, 9.5, 6, 6, 90, 90); $p.CloseFigure()
        $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#0F6CBD'))), $p)
        $pen = New-Object Drawing.Pen ([Drawing.Color]::White), 1.6; $pen.StartCap = $pen.EndCap = $pen.LineJoin = 'Round'
        $g.DrawLines($pen, [Drawing.PointF[]]@((New-Object Drawing.PointF 3.5, 10), (New-Object Drawing.PointF 6, 7), (New-Object Drawing.PointF 8.5, 9), (New-Object Drawing.PointF 12.5, 4.5)))
        $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $b.Dispose()
        [pscustomobject]@{ Size = $s; Data = $m.ToArray() }
    }
    $w = New-Object IO.BinaryWriter ([IO.File]::Create("$tmp\app.ico"))
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$png.Count); $off = 6 + 16 * $png.Count
    foreach ($i in $png) { $d = [byte]($i.Size % 256); $w.Write($d); $w.Write($d); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$i.Data.Length); $w.Write([uint32]$off); $off += $i.Data.Length }
    foreach ($i in $png) { $w.Write([byte[]]$i.Data) }
    $w.Close()

    # --- oversæt
    $csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /warn:4 "/out:$tmp\QC Chart Builder.exe" "/win32icon:$tmp\app.ico" "/win32manifest:$src\app.manifest" `
        "/resource:$tmp\app.html,app.html" "/resource:$src\bro.js,bro.js" "/resource:$tmp\version.txt,version.txt" `
        "/reference:$lib\Microsoft.Web.WebView2.Core.dll" "/reference:$lib\Microsoft.Web.WebView2.WinForms.dll" `
        /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "$src\Program.cs"
    if ($LASTEXITCODE) { throw 'Programmet kunne ikke oversættes.' }
    New-Item -ItemType Directory -Force $out | Out-Null
    Copy-Item "$lib\*.dll" $out -Force
    Copy-Item "$lib\LICENSE.txt" "$out\WebView2-licens.txt" -Force
    Copy-Item "$tmp\QC Chart Builder.exe" $out -Force
    "Færdig: $out\QC Chart Builder.exe (appens version $ver)"
}
finally { Remove-Item $tmp -Recurse -Force }
