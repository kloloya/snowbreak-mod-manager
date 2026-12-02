@echo off
chcp 65001 >nul
cd /d "%~dp0"
set CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo 找不到 csc.exe
  pause & exit /b 1
)
taskkill /f /im mod管理器.exe >nul 2>&1
"%CSC%" /nologo /target:winexe /codepage:65001 /optimize+ /win32icon:"%~dp0icons\手机工具.ico" /out:"%~dp0mod管理器.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll /reference:System.dll "%~dp0ModManager.cs"
if errorlevel 1 (
  echo.
  echo [编译失败] 看上面的错误行
  pause & exit /b 1
)
copy /y "%~dp0mod管理器.exe" "%USERPROFILE%\Desktop\mod管理器.exe" >nul
echo.
echo [编译成功] 已更新桌面
start "" "%USERPROFILE%\Desktop\mod管理器.exe"