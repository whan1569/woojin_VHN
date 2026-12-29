@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [BUILD] .NET Framework C# compiler not found.
  exit /b 1
)
if not exist bin mkdir bin
if exist bin\AnslDirect.exe del /q bin\AnslDirect.exe
"%CSC%" /nologo /target:exe /platform:x86 /out:bin\AnslDirect.exe Program.cs
if errorlevel 1 exit /b 1
bin\AnslDirect.exe --self-test
exit /b %errorlevel%
