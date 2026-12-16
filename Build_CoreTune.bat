@echo off
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] csc.exe not found.
    pause
    exit /b 1
)
echo [BUILD] Compiling CoreTune.exe...
"%CSC%" /utf8output /target:winexe /optimize+ /win32icon:CoreTune.ico /out:CoreTune.exe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll Program.cs
if %errorlevel% neq 0 (
    echo [ERROR] CoreTune.exe compilation failed.
    pause
    exit /b 1
)
echo [BUILD] Compiling CoreTune_Setup.exe...
"%CSC%" /utf8output /target:winexe /optimize+ /win32icon:CoreTune.ico /out:CoreTune_Setup.exe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll Setup.cs
if %errorlevel% neq 0 (
    echo [ERROR] CoreTune_Setup.exe compilation failed.
    pause
    exit /b 1
)
echo [OK] Built CoreTune.exe and CoreTune_Setup.exe
pause
