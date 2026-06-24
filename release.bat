@echo off
echo ==================================================
echo         MyWin Release Packager (v1.0.0-beta)
echo ==================================================
echo.

:: 1. Run environment setup to compile and build links
echo [1/3] Compiling and setting up binaries...
call setup.bat
if not exist bin\mywin.exe (
    echo.
    echo [ERROR] Build and setup failed. Can't package release.
    exit /b 1
)

:: 2. Create zip archive using PowerShell
echo.
echo [2/3] Creating release zip archive...
if exist mywin-v1.0.0-beta.zip del mywin-v1.0.0-beta.zip

powershell -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -Path bin\* -DestinationPath mywin-v1.0.0-beta.zip -Force"

if not exist mywin-v1.0.0-beta.zip (
    echo.
    echo [ERROR] Packaging failed. Zip archive was not created.
    exit /b 1
)

:: 3. Finish packaging
echo.
echo [3/3] Packaging completed successfully!
echo Release archive generated: mywin-v1.0.0-beta.zip
echo.
echo ==================================================
echo [SUCCESS] Package is ready for GitHub Releases!
echo ==================================================
