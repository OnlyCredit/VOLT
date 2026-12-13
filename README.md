# VOLT

A Windows x64 performance dashboard and settings editor for Call of Duty.

[Download the Windows preview](https://github.com/OnlyCredit/VOLT/releases/tag/v0.3.0) · [Release checksums](https://github.com/OnlyCredit/VOLT/releases/download/v0.3.0/SHA256SUMS.txt)

![VOLT overview with simulated sensor readings](preview.png)

## Quick check

Start a 60-second passive recording and play normally. Stop early or let it finish. Compare live values with run averages and peaks, then export a local CSV before starting another run. This measures system activity without rendering a synthetic workload. Use Benchmarks for frame-time CSV comparisons.

NVIDIA sensor data comes from the installed system NVML library on adapter 0. Fan target is a percentage, not measured RPM. GPU load falls back to Windows 3D activity. CPU temperature is the maximum available CPU reading from an existing Libre Hardware Monitor WMI provider. Missing readings are excluded from summaries. No driver installation or administrator access is requested.

## COD26 FPS preset

Close the game, then select **Apply FPS preset** on Overview or Graphics. VOLT finds %LOCALAPPDATA%/Activision/Call of Duty/Players/s.1.0.cod26.txt and backs it up locally before editing. Restore from Graphics. If the game has never created this file, launch it once and exit.

The preset disables the FPS cap, sets the stored game/menu/background limits to 250/120/30 and adjusts effects, textures, shadows, motion blur and geometry. See FPS.txt for the exact allowlist. Only unique matching settings are edited. Hardware detection, GPU-specific features including DLSS, display settings, audio, input and unrelated preferences stay as they were. A previous full-file replacement requires your own original backup to recover lost preferences. This preset is independent of the four manual guides.

## First session

1. Run VOLT.exe. This is an unsigned, self-contained .NET 8 WPF preview. Opening it leaves your settings alone.
2. Check **Overview** for system-wide CPU, RAM and busiest 3D engine readings. Missing counters display a dash. Load estimates are hints and cannot isolate the game.
3. In **Session**, review Game Mode, game capture and the optional High performance plan. A different power plan can increase power use. Windows changes are backed up before application. Keep VOLT open. Automatic recovery watches for cod.exe to appear and exit. Closing VOLT also restores changes from the current session. After a crash use **Recovery**.
4. In **Graphics**, close the game and choose a profile and the active settings file from %LOCALAPPDATA%/Activision/Call of Duty/Players or Documents/Call of Duty/players. Confirm the exact edits. Only the previewed keys change. Verify the result in game. Graphics changes persist until you use **Restore graphics backup** in Graphics. Cloud sync and game updates can overwrite them.
5. **Network** measures ICMP to a host you choose, defaulting to Cloudflare. **Benchmarks** imports single-process comma-delimited CSVs with at least 100 positive FrameTime or MsBetweenPresents values in milliseconds. Use decimal points and avoid embedded commas. Average FPS uses mean frame time. The 1% low uses mean frame time of the slowest 1% rounded up.

## Scope and recovery

The editor recognizes selected options.*.cst and s.*.txt / txt0 / txt1 layouts. It skips duplicate keys and unknown formats. It can disable depth of field and velocity blur and adjust selected shadow, tessellation, weather and volumetric settings when the file lists supported choices. For COD26, the optional DLSS control sets Maximum Performance and Transformer if DLSS is already selected and both choices are present. Other guide items are manual. No memory access, injection, driver changes or background process termination.

Local backups and comparison history live in `%LOCALAPPDATA%\OnlyCredit\VOLT`. Keep backups private. Only one graphics backup can be active. If a file changes externally, VOLT refuses to overwrite it. Preserve the newer file before manual recovery. The Original field in graphics.json contains the original bytes encoded as Base64.

Tested with synthetic settings and frame times. Live game compatibility and performance gains are unverified. Independent project, unaffiliated with Activision.

## Build on Windows

With the .NET 8 SDK installed, run `dotnet publish -c Release -o dist`. Running `dist\VOLT.exe --test` checks simulated Windows recovery, sample graphics edits, frame-time math and page layout. It writes a demo preview.png in the working directory. The file round trip is skipped while cod.exe is running.
