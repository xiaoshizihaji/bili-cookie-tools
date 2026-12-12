$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $root 'src'
$out  = Join-Path $root 'tools'
$csc  = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (!(Test-Path $csc)) { Write-Host "csc.exe not found"; exit 1 }
if (!(Test-Path $out)) { New-Item -ItemType Directory -Path $out -Force | Out-Null }

$ref = @(
  'System.dll','System.Core.dll','System.Windows.Forms.dll',
  'System.Drawing.dll','System.Web.Extensions.dll','System.Management.dll'
) | ForEach-Object { '/reference:' + $_ }

$common = @('/nologo','/target:winexe','/platform:anycpu','/optimize+','/codepage:65001')

Write-Host "[1/4] LoginBili.exe"
& $csc @common @ref /out:"$(Join-Path $out 'LoginBili.exe')" (Join-Path $src 'InjectorLite.cs') (Join-Path $src 'EncryptCk.cs')
if ($LASTEXITCODE -ne 0) { Write-Host "LoginBili.exe build failed"; exit 1 }

Write-Host "[2/4] CookieTool.exe"
& $csc @common @ref /out:"$(Join-Path $out 'CookieTool.exe')" (Join-Path $src 'CkTool.cs') (Join-Path $src 'EncryptCk.cs')
if ($LASTEXITCODE -ne 0) { Write-Host "CookieTool.exe build failed"; exit 1 }

Write-Host "[3/4] ExtractCookie.exe"
& $csc @common @ref /out:"$(Join-Path $out 'ExtractCookie.exe')" (Join-Path $src 'Extractor.cs')
if ($LASTEXITCODE -ne 0) { Write-Host "ExtractCookie.exe build failed"; exit 1 }

Write-Host "[4/4] ExportCookie.exe"
& $csc @common @ref /out:"$(Join-Path $out 'ExportCookie.exe')" (Join-Path $src 'Exporter.cs')
if ($LASTEXITCODE -ne 0) { Write-Host "ExportCookie.exe build failed"; exit 1 }

Write-Host ""
Get-ChildItem -LiteralPath $out -Filter '*.exe' | ForEach-Object {
  Write-Host ("  " + $_.Name + "  " + [Math]::Round($_.Length/1KB,1) + "KB")
}
Write-Host "BUILD OK"
exit 0