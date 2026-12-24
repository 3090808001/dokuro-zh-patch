@echo off
setlocal
chcp 65001 >nul
rem Build patch from your own game copy and install it.
rem Usage: build_patch.bat ["Dokuro game dir"] [-NoInstall]
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build_patch.ps1" %*
if errorlevel 1 pause
