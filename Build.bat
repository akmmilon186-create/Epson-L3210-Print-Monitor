@echo off
setlocal
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET SDK not found. Build this project with GitHub Actions or install .NET SDK 8.
  pause
  exit /b 1
)
dotnet restore EpsonPrintMonitor.csproj
if errorlevel 1 goto failed
dotnet build EpsonPrintMonitor.csproj --configuration Release --no-restore
if errorlevel 1 goto failed
echo.
echo Build output: bin\Release\net48\EpsonPrintMonitor.exe
pause
exit /b 0
:failed
echo.
echo BUILD FAILED.
pause
exit /b 1
