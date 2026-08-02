@echo off
chcp 65001 >nul
title JX Universal Storage 450 v0.8.3 Full Installer
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0INSTALL_JX_UniversalStorage.ps1"
if errorlevel 1 (
    echo.
    echo 安裝沒有完成。請查看同資料夾的 INSTALL_RESULT.txt。
    pause
)
