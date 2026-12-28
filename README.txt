Epson L3210 Print Monitor - Updated Source Package

Target:
- Windows 7 64-bit
- Epson L3210
- .NET Framework 4.x compiler available on Windows

Changes in this revision:
1. Ten visibly different illustrated nature scenes are drawn (mustard field, rice field,
   mountains, river, sunflowers, forest, mango orchard, water-lily pond, sunset, meadow).
2. Theme changes every 2 seconds.
3. The popup filters for Epson L3210 queues and ignores jobs that are only waiting.
4. It shows page progress only when the Windows print queue reports PagesPrinted > 0.
   If the driver reports the total but does not update printed pages, the popup says so
   and uses an indeterminate progress bar. It does not invent a page number.
5. Popup remains configured for bottom-right placement and closes 2 seconds after
   the print job disappears from the active queue.

Important limitation:
The current-page display depends on the Epson driver / Windows print spooler reporting
NumberOfPagesPrinted correctly. If the driver does not expose or update that value,
software cannot guarantee an exact live physical-page count from this queue interface.
In that case this build intentionally displays an explanatory message instead of a
misleading 0/N or guessed number.

Build locally:
Run Build.bat on a Windows machine with the .NET Framework 64-bit compiler installed.
The executable will be created as EpsonPrintMonitor.exe in the same folder.

GitHub Actions:
Upload the contents of this folder to the repository root (Program.cs, Build.bat,
README.txt, and .github/workflows/build-windows-exe.yml), then run the
"Build Epson Print Monitor (Windows EXE)" workflow.
