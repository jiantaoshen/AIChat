@echo off
REM Set up .NET, Node, Ollama/Qwen, and the frontend/backend dependencies.
setlocal

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\setup.ps1"
if errorlevel 1 (
  echo.
  echo Setup failed. Read the error above.
  pause
  exit /b 1
)

echo.
pause
endlocal
