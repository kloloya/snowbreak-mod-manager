$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { Write-Host "找不到 csc.exe"; Read-Host; exit 1 }
Get-Process -Name 'mod管理器' -ErrorAction SilentlyContinue | Stop-Process -Force
$exe = Join-Path $PSScriptRoot 'mod管理器.exe'
$args = @(
  '/nologo', '/target:winexe', '/codepage:65001', '/optimize+',
  ('/win32icon:' + (Join-Path $PSScriptRoot 'icons\手机工具.ico')),
  ('/out:' + $exe),
  '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll',
  '/reference:System.Core.dll', '/reference:System.dll',
  (Join-Path $PSScriptRoot 'src\ModManager.cs')
)
& $csc $args
if ($LASTEXITCODE -ne 0) { Write-Host "[编译失败]"; Read-Host; exit 1 }
Write-Host "[编译成功] $exe" -ForegroundColor Green
Start-Process $exe