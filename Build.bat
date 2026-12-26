@echo off
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
 echo .NET Framework compiler not found.
 pause
 exit /b 1
)
"%CSC%" /nologo /target:winexe /platform:x64 /out:EpsonPrintMonitor.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Printing.dll /r:WindowsBase.dll Program.cs
if errorlevel 1 pause
