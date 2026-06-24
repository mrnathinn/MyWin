@echo off
echo ==================================================
echo         MyWin BusyBox Environment Setup
echo ==================================================
echo.

:: 1. Compile the project
call build.bat
if not exist bin\mywin.exe (
    echo.
    echo [ERROR] Compilation failed! bin\mywin.exe was not generated.
    exit /b 1
)

:: 2. Create hardlinks for BusyBox routing
echo.
echo Creating utility shortcuts (hardlinks) in bin\ folder...
cd bin

for %%c in (clear winadvancedinfo winclipfind wincrypt windns windrop winhash winmonitor winfetch winnettool winnettoring winpaste winports winpsx winpwd wintouch wintrash winuptime winwifi) do (
    if exist %%c.exe del %%c.exe
    mklink /H %%c.exe mywin.exe >nul 2>&1
    if errorlevel 1 (
        :: Fallback to copying if hardlinks fail
        copy /Y mywin.exe %%c.exe >nul
    )
)

:: Keep mywin.exe as the primary router entry point
echo Kept bin\mywin.exe as the primary BusyBox routing binary.

cd ..
echo.
echo ==================================================
echo [SUCCESS] Setup completed! 
echo All tools are ready in bin\ folder.
echo ==================================================
