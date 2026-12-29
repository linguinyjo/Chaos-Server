@echo off
setlocal

:: Gathers the game data that goes to the server in one folder, ready to upload.
:: Usage: copy_data_files_for_release.bat [destination folder]
:: The destination becomes an exact copy: files that are no longer in the game are removed from it.
::
:: Left out on purpose: Access, because the live server has its own.
:: Player saves are in Data\Saved, which this script never touches.

set "SOURCE_BASE=%~dp0..\Data\Configuration"
set "DEST_BASE=%~1"
if "%DEST_BASE%"=="" set "DEST_BASE=C:\Chaos-Release\Data-Latest\Configuration"

:: Every folder the server loads (see the "Directory" entries in Chaos\appsettings.json)
set "FOLDERS=LootTables MapData MapInstances MetaData Quests Templates WorldMaps WorldMapsNodes"

:: Check first, so a missing folder never leaves half a release behind
for %%F in (%FOLDERS%) do (
    if not exist "%SOURCE_BASE%\%%F\" (
        echo ERROR: Folder %%F does not exist in "%SOURCE_BASE%". Nothing was copied.
        goto :failed
    )
)

for %%F in (%FOLDERS%) do (
    echo Copying %%F...
    robocopy "%SOURCE_BASE%\%%F" "%DEST_BASE%\%%F" /MIR /MT:8 /R:2 /W:1 /NFL /NDL /NJH /NJS /NP >nul
    if errorlevel 8 (
        echo ERROR: Copying %%F failed. Do not upload this release.
        goto :failed
    )
)

echo.
echo Done. The data is in "%DEST_BASE%"
if "%~1"=="" pause
exit /b 0

:failed
if "%~1"=="" pause
exit /b 1
