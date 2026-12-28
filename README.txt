Epson L3210 Print Monitor - MSBuild source package

Replace these repository files:
- Program.cs
- EpsonPrintMonitor.csproj
- Build.bat
- README.txt
- .github/workflows/build-windows-exe.yml

Keep .github/workflows/build-windows-exe.yml at exactly that path.

Important diagnosis:
The linked GitHub Actions run still executed the old direct csc.exe workflow, and the
checked-in project file was also still the older version. This package switches the
workflow to the .NET SDK/MSBuild path and enables WPF references required by the
System.Printing LocalPrintServer API through ReachFramework.

After uploading/replacing all files, commit to main and verify the new run's log begins
with "Setup .NET SDK" and "Restore and build .NET Framework 4.8 x64".
If the log still shows "$compiler = ... csc.exe", the old workflow is still in the repository.

Not yet tested on the user's Windows 7 computer. Exact live page progress depends on
the Epson driver reporting page information to the Windows print queue.
