@echo off
rem Builds LinkPilot.exe with the C# compiler built into Windows, then registers it.
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Could not find csc.exe ^(.NET Framework 4^).
  pause
  exit /b 1
)

echo Building LinkPilot.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:LinkPilot.ico /out:LinkPilot.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll LinkPilot.cs
if errorlevel 1 (
  echo.
  echo Build failed.
  pause
  exit /b 1
)

echo Registering LinkPilot ...
LinkPilot.exe --register
