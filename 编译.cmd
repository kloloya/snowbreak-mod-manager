@echo off
chcp 936 >nul
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocsc
taskkill /f /im mod管理器.exe >nul 2>&1
"%CSC%" /nologo /target:winexe /codepage:65001 /optimize+ /win32icon:"%~dp0icons\手机工具.ico" /out:"%~dp0mod管理器.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll /reference:System.dll "%~dp0src\ModManager.cs"
if errorlevel 1 goto fail
echo.
echo [编译成功] 已生成 mod管理器.exe
start "" "%~dp0mod管理器.exe"
exit /b 0

:nocsc
echo 找不到 csc.exe，请确认已安装 .NET Framework 4.x
pause
exit /b 1

:fail
echo.
echo [编译失败] 请看上面的错误行
pause
exit /b 1