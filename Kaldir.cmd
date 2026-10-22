@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Kaldir.ps1"
set "layer_remove_exit=%errorlevel%"
echo.
pause
exit /b %layer_remove_exit%
