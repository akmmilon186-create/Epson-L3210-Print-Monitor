Epson L3210 Print Monitor - Complete Source Package

Included:
- Program.cs
- Build.bat
- README.txt
- .github/workflows/build-windows-exe.yml

GitHub build:
1. Upload/replace these files in the repository root, preserving the .github/workflows folder path.
2. Commit changes to main.
3. Open Actions and run "Build Epson Print Monitor (Windows EXE)".
4. Download the artifact named Epson-L3210-Print-Monitor-Windows-x64.

Build references:
The source uses System.Printing (LocalPrintServer, PrintQueue and PrintSystemJobInfo).
The workflow explicitly references System.Printing.dll, ReachFramework.dll and WindowsBase.dll
from the .NET Framework 4.8 reference assemblies, along with the standard framework assemblies.

Important:
This package has not been compiled or tested on the user's Windows 7 PC in this session.
Exact live page progress still depends on what the Epson driver reports to the Windows print queue.
If the driver does not update the printed-page count, exact live physical page progress cannot
be guaranteed. The application should not invent page counts.
