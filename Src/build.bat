@echo off
setlocal enabledelayedexpansion

echo =====================================================================
echo Building High-Compression Portable Single-File Executable (~26MB)
echo =====================================================================

rem Terminate running instances
taskkill /F /IM SnowLauncher.exe >nul 2>&1

if not exist publish mkdir publish

echo Publishing ultra-compact single-file executable...
dotnet publish SnowLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=true -p:TrimMode=partial -p:_SuppressWinFormsTrimError=true -p:IncludeNativeLibrariesForSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeAllContentForSelfExtract=false -o publish /nologo

rem Delete any stray PDBs
del /q publish\*.pdb >nul 2>&1

if %ERRORLEVEL% EQU 0 (
    echo.
    echo BUILD SUCCESSFUL! Compressed Portable Executable Generated:
    echo 1. publish\SnowLauncher.exe
) else (
    echo.
    echo BUILD FAILED with error code %ERRORLEVEL%
    exit /b %ERRORLEVEL%
)
