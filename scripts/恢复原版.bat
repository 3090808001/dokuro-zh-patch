@echo off
setlocal
rem Restore original files. Run this file from the game's _mod folder.
set ROOT=%~dp0..
if not exist "%ROOT%\_mod\backup_original\Assembly-CSharp.dll.bak" (
  echo [ERROR] _mod\backup_original not found. Use Steam "Verify integrity of game files" to restore.
  pause & exit /b 1
)
copy /Y "%ROOT%\_mod\backup_original\Assembly-CSharp.dll.bak" "%ROOT%\main_Data\Managed\Assembly-CSharp.dll" >nul
copy /Y "%ROOT%\_mod\backup_original\mainData.bak" "%ROOT%\main_Data\mainData" >nul
copy /Y "%ROOT%\_mod\backup_original\sharedassets0.assets.bak" "%ROOT%\main_Data\sharedassets0.assets" >nul
del /Q "%ROOT%\main_Data\Managed\DokuroKeys.dll" >nul 2>nul
if errorlevel 1 echo [FAILED] restore failed & pause & exit /b 1
echo Original files restored ^(English text, original keys, original resolution^).
pause
