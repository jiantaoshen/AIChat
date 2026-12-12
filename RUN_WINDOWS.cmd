@echo off
REM Launch the .NET 10 backend with LLamaSharp and Kokoro, the Next.js frontend, and the browser.
setlocal

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-dev.ps1"
if errorlevel 1 (
  echo.
  echo Startup failed. Read the error above.
  pause
  exit /b 1
)

endlocal
