$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$outDir = Join-Path $root "Tests\bin"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$exe = Join-Path $outDir "TestNewsTicker.exe"
& $csc /nologo /target:exe /platform:anycpu /out:$exe `
    /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll /reference:System.Xml.Linq.dll `
    (Join-Path $root "Source\NewsLoader.cs") `
    (Join-Path $root "Source\NewsTickerBuilder.cs") `
    (Join-Path $root "Tests\TestNewsTicker.cs")
if ($LASTEXITCODE -ne 0) { throw "Test compilation failed." }
& $exe
exit $LASTEXITCODE
