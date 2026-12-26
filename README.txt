Epson L3210 Print Monitor — GitHub Actions build package

This package contains:
- Program.cs: compact 280x132 popup with ten locally drawn nature themes.
- .github/workflows/build-windows-exe.yml: GitHub Actions workflow to compile a Windows x64 EXE.
- Build.bat: local Windows build option.

GitHub build:
1. Create a new GitHub repository.
2. Upload all files and folders from this ZIP (including hidden .github folder).
3. Open the repository's Actions tab.
4. Select "Build Epson Print Monitor (Windows EXE)" and click Run workflow,
   or push to main/master.
5. When the run is green, open the completed workflow run and download the
   artifact named Epson-L3210-Print-Monitor-Windows-x64.

Compatibility and limitations:
- Built as a .NET Framework 4.x Windows desktop application and x64.
- Intended for Windows 7 64-bit, but must be tested on the target PC.
- Page totals/progress are only displayed if the printer driver reports them
  to the Windows print spooler. The app does not fabricate page counts.
- Popup is hidden until a print job is detected and closes 2 seconds after
  the queue reports the job has ended.
- Ten illustrated nature themes rotate every 2 seconds while the app runs.
