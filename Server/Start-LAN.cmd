@echo off
setlocal
cd /d "%~dp0"
title Ximi - PvP
set "MODE=--lan"
if /i "%~1"=="local" set "MODE="
if /i "%~1"=="google" set "MODE=--google"
if not exist .venv\Scripts\python.exe (
    where py >nul 2>&1
    if errorlevel 1 (python -m venv .venv) else (py -3 -m venv .venv)
)
if not exist .venv\Scripts\python.exe goto fail
.venv\Scripts\python.exe -c "import sys; assert sys.version_info >= (3,11)" || goto fail
.venv\Scripts\python.exe -c "import aiohttp, jwt, cryptography" 2>nul || .venv\Scripts\python.exe -m pip install -r requirements.txt || goto fail
if not "%MODE%"=="--lan" goto serve
echo Ximi LAN - Only on trusted networks. Use 127.0.0.1 on this computer.
echo On the other PC copy the host LAN IPv4 address, then paste it in the PvP menu.
ipconfig | findstr /i IPv4
:serve
echo Leave this window open. Check http://127.0.0.1:8787/health
.venv\Scripts\python.exe server.py %MODE%
pause
exit /b
:fail
echo Python 3.11+ and Internet for first installation are required.
pause
exit /b 1
