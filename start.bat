@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul || (echo The .NET SDK was not found. Install it from https://dotnet.microsoft.com/download & goto :fail)
echo Building Taskify...
dotnet build -c Release -v q --nologo || goto :fail
start "" "bin\Release\net10.0-windows\Taskify.exe"
goto :eof

:fail
echo.
echo Something went wrong, see the messages above.
pause
