@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set REF=%ProgramFiles(x86)%\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8

if not exist "%CSC%" (
  echo .NET Framework C# compiler not found.
  pause
  exit /b 1
)

if not exist "%REF%\System.Printing.dll" (
  echo .NET Framework 4.8 reference assemblies are required to compile this source.
  echo Please build with GitHub Actions or install the .NET Framework 4.8 Developer Pack.
  pause
  exit /b 1
)

"%CSC%" /noconfig /nostdlib+ /nologo /target:winexe /platform:x64 /optimize+ /out:EpsonPrintMonitor.exe ^
 /reference:"%REF%\mscorlib.dll" ^
 /reference:"%REF%\System.dll" ^
 /reference:"%REF%\System.Core.dll" ^
 /reference:"%REF%\System.Drawing.dll" ^
 /reference:"%REF%\System.Windows.Forms.dll" ^
 /reference:"%REF%\System.Printing.dll" ^
 /reference:"%REF%\ReachFramework.dll" ^
 /reference:"%REF%\WindowsBase.dll" ^
 Program.cs

if errorlevel 1 (
  echo.
  echo BUILD FAILED.
  pause
  exit /b 1
)

echo.
echo BUILD SUCCESS: EpsonPrintMonitor.exe
pause
