@echo off
chcp 65001 >nul
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if errorlevel 1 (echo. & echo 编译失败。 & pause & exit /b 1)
echo.
echo 全部编译成功，输出在 tools 目录。
pause