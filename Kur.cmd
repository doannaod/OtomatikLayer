@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Kur.ps1"
set "layer_setup_exit=%errorlevel%"
echo.
pause
exit /b %layer_setup_exit%
