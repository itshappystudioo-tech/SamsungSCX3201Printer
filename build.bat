@echo off
title Samsung SCX-3201 Printer Controller - Build
echo ========================================
echo Samsung SCX-3201 Printer Controller
echo One-Click Build
echo ========================================
echo.
echo Checking for PowerShell...
where powershell >nul 2>nul
if %errorlevel% neq 0 (
    echo ERROR: PowerShell not found!
    echo Please install PowerShell or run build.ps1 manually.
    pause
    exit /b 1
)

echo Starting build...
echo.
powershell -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if %errorlevel% neq 0 (
    echo.
    echo Build failed! Check errors above.
    pause
    exit /b 1
)
