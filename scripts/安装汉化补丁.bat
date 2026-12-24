@echo off
setlocal
rem Dokuro zh + keys + 1080p installer. Run this file from the game's _mod folder.
set ROOT=%~dp0..
if not exist "%ROOT%\main.exe" (
  echo [ERROR] main.exe not found. Extract the archive into the Dokuro game folder ^(next to main.exe^) and run again.
  pause & exit /b 1
)
set BK=%ROOT%\_mod\backup_original
if not exist "%BK%" mkdir "%BK%"
if not exist "%BK%\Assembly-CSharp.dll.bak" copy /Y "%ROOT%\main_Data\Managed\Assembly-CSharp.dll" "%BK%\Assembly-CSharp.dll.bak" >nul
if not exist "%BK%\mainData.bak" copy /Y "%ROOT%\main_Data\mainData" "%BK%\mainData.bak" >nul
if not exist "%BK%\sharedassets0.assets.bak" copy /Y "%ROOT%\main_Data\sharedassets0.assets" "%BK%\sharedassets0.assets.bak" >nul
copy /Y "%ROOT%\_mod\patched\Assembly-CSharp.dll" "%ROOT%\main_Data\Managed\Assembly-CSharp.dll" >nul
copy /Y "%ROOT%\_mod\patched\DokuroKeys.dll" "%ROOT%\main_Data\Managed\DokuroKeys.dll" >nul
copy /Y "%ROOT%\_mod\patched\mainData" "%ROOT%\main_Data\mainData" >nul
copy /Y "%ROOT%\_mod\patched\sharedassets0.assets" "%ROOT%\main_Data\sharedassets0.assets" >nul
if errorlevel 1 echo [FAILED] install failed & pause & exit /b 1
echo Patch installed. Run main.exe to play.
echo To restore originals, run the restore bat inside _mod.
pause
