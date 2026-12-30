@echo off
setlocal
cd /d "%~dp0.."
set "GAME=Builds\Integrated-Windows\VRBoxing-Integrated.exe"
if not exist "%GAME%" (
    echo Build the integrated game first from Unity or Tools\Build-Windows.cmd.
    pause
    exit /b 1
)
echo Run one server first. Choose PVP / GOOGLE - local server in both windows.
start "Ximi 1" "%GAME%" -screen-fullscreen 0 -screen-width 880 -screen-height 640
timeout /t 2 /nobreak >nul
start "Ximi 2" "%GAME%" -screen-fullscreen 0 -screen-width 880 -screen-height 640
