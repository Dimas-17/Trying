@echo off
rem Builds DrinkReminder.exe with the C# compiler that ships with Windows.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Could not find the .NET Framework C# compiler.
  pause
  exit /b 1
)

cd /d "%~dp0"
"%CSC%" /nologo /target:winexe /optimize+ /out:DrinkReminder.exe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll DrinkReminder.cs
if errorlevel 1 (
  echo.
  echo Build failed.
  pause
  exit /b 1
)

echo.
echo Built DrinkReminder.exe. Double-click it to start.
pause
