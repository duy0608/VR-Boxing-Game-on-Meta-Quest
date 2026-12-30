@echo off
setlocal
cd /d "%~dp0.."
if not defined UNITY_EDITOR set "UNITY_EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe"
if not exist "%UNITY_EDITOR%" (
    echo Unity 6000.3.28f1 not found. Set UNITY_EDITOR to the full path to Unity.exe or use the Unity menu.
    pause
    exit /b 1
)
if exist "Temp\UnityLockfile" (
    echo Close this project in Unity first or build from VR Boxing - Integration - Build Integrated Windows.
    pause
    exit /b 1
)
if not exist Logs mkdir Logs
echo Building from "%CD%". See Logs\build-windows.log for progress.
"%UNITY_EDITOR%" -batchmode -quit -projectPath "%CD%" -buildTarget Win64 -executeMethod VRBoxing.Integration.Editor.IntegratedSceneTools.BuildWindows -logFile "%CD%\Logs\build-windows.log"
if errorlevel 1 (
    echo Build failed. Check Logs\build-windows.log.
    pause
    exit /b 1
)
echo Build complete. Open Tools\Play-Two.cmd to launch both clients.
pause
