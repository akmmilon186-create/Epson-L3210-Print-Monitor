Epson L3210 Print Monitor - Updated Complete Source

Replace these files in the repository root:
- Program.cs
- EpsonPrintMonitor.csproj
- Build.bat
- README.txt
- .github/workflows/build-windows-exe.yml

Keep the workflow path exactly:
.github/workflows/build-windows-exe.yml

This build uses the .NET SDK/MSBuild and the .NET Framework 4.8 reference assemblies
NuGet package. It avoids calling csc.exe directly and manually assembling framework
reference paths. The project targets .NET Framework 4.8, x64, Windows Forms and WPF
references required by System.Printing.

GitHub:
1. Extract this ZIP.
2. Upload/replace all five items above, preserving the .github/workflows folder.
3. Commit to main.
4. Open Actions and inspect the newest run.

The source has not been compiled or tested on the user's Windows 7 computer in this session.
A successful CI build does not prove accurate page counts: live printed-page progress still
depends on the Epson driver exposing updated page information.
