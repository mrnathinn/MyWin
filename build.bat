@echo off

rem Ensure output directory exists
if not exist bin mkdir bin

rem Compile each .cs file in src into its own executable
for %%F in (src\*.cs) do (
    set "filename=%%~nF"
    echo Compiling %%F -> bin\%%filename%%.exe
    C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:exe /platform:x64 /out:bin\%%filename%%.exe /main:%%filename%% %%F
)

echo All utilities compiled.
