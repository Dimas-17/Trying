@echo off
rem Builds DrinkReminder.exe with the C# compiler that ships with Windows.
rem Pass /ci to skip the "press a key" pause at the end.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Couldn't find the C# compiler that comes with Windows ^(.NET Framework 4^).
  echo Turn on ".NET Framework 4.8" in "Turn Windows features on or off", then run this again.
  set RESULT=1
  goto done
)

cd /d "%~dp0"
"%CSC%" /nologo /target:winexe /optimize+ /out:DrinkReminder.exe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll src\*.cs
if errorlevel 1 (
  echo.
  echo Build failed. The messages above say which line has the problem.
  set RESULT=1
  goto done
)

echo.
echo Built DrinkReminder.exe. Double-click it to start.
set RESULT=0

:done
if /i not "%~1"=="/ci" pause
exit /b %RESULT%
