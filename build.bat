@echo off
echo Compiling MyWin v1.0.0-beta...

:: Ensure output directory exists
if not exist bin mkdir bin

:: Unified compile targeting .NET Framework 4.7.2 x64
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:exe /platform:x64 /out:bin\mywin.exe /main:CustomTools.MainRouter /r:System.Windows.Forms.dll /r:Microsoft.VisualBasic.dll /r:System.Management.dll src\*.cs

echo Compilation completed.
