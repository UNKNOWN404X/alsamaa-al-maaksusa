@echo off
setlocal EnableExtensions
chcp 65001 >nul
cd /d "%~dp0"
title Shaqlebha - unknown x elias vair

echo ============================================
echo   Shaqlebha  -  unknown x elias vair
echo ============================================
echo Folder: "%CD%"
echo.

for %%F in (Shaqlebha.cs logo.png logo.ico) do (
  if not exist "%CD%\%%F" (
    echo [ERROR] Missing file: %%F
    echo Make sure you extracted the whole zip first, then run this file
    echo from inside the extracted folder.
    pause
    exit /b 1
  )
)

set "LOG=%CD%\build-log.txt"
echo Build started %DATE% %TIME% > "%LOG%"
echo Folder: "%CD%" >> "%LOG%"

rem If an older copy is running in the tray, close it so the exe can be replaced.
taskkill /f /im Shaqlebha.exe >nul 2>&1
timeout /t 1 >nul

set "CSC64=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "CSC32=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if exist "%CD%\Shaqlebha.exe" del /q "%CD%\Shaqlebha.exe" >nul 2>&1
if exist "%CD%\Shaqlebha.exe" (
  echo [ERROR] Could not replace Shaqlebha.exe - it is still running.
  echo Right-click its tray icon near the clock, choose Exit, then run this again.
  pause
  exit /b 1
)

if exist "%CSC64%" (
  echo Building with 64-bit compiler...
  call :build "%CSC64%"
  if exist "%CD%\Shaqlebha.exe" goto :success
  echo 64-bit build did not produce the exe, trying 32-bit...
)

if exist "%CSC32%" (
  echo Building with 32-bit compiler...
  call :build "%CSC32%"
  if exist "%CD%\Shaqlebha.exe" goto :success
)

echo.
echo [ERROR] Shaqlebha.exe was not created. Build log:
echo --------------------------------------------
type "%LOG%"
echo --------------------------------------------
echo Take a screenshot of this window and send it back for help.
pause
exit /b 1

:build
"%~1" /nologo /optimize+ /target:winexe /platform:anycpu /codepage:65001 /win32icon:"%CD%\logo.ico" /resource:"%CD%\logo.png",Shaqlebha.logo.png /out:"%CD%\Shaqlebha.exe" "%CD%\Shaqlebha.cs" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll >> "%LOG%" 2>&1
echo Compiler exit code: %ERRORLEVEL% >> "%LOG%"
exit /b 0

:success
echo.
echo [OK] Shaqlebha.exe is ready:
dir /b "%CD%\Shaqlebha.exe"
echo Opening it now... The hotkey can be changed from inside the app.
start "" "%CD%\Shaqlebha.exe"
timeout /t 3 >nul
exit /b 0
