![VOLT — Call of Duty performance tools for Windows](assets/volt.svg)

<div align="center">

**45 preset settings**　 ·　 **60-second sensor checks**　 ·　 **Windows x64**

[![Download VOLT.exe for Windows](https://img.shields.io/badge/Download_VOLT.exe-Windows_x64-50e9d3?style=for-the-badge&labelColor=211b3d)](https://github.com/OnlyCredit/VOLT/releases/latest/download/VOLT.exe)
[![Latest release](https://img.shields.io/github/v/release/OnlyCredit/VOLT?style=for-the-badge&label=Release&labelColor=211b3d&color=ab88ff)](https://github.com/OnlyCredit/VOLT/releases/latest)

[All releases](https://github.com/OnlyCredit/VOLT/releases)　 ·　 [Verify download](https://github.com/OnlyCredit/VOLT/releases/latest/download/SHA256SUMS.txt)　 ·　 [Source ZIP](https://github.com/OnlyCredit/VOLT/archive/refs/heads/main.zip)　 ·　 [Report a bug](https://github.com/OnlyCredit/VOLT/issues/new)

</div>

VOLT helps you tune Call of Duty and see how your PC handles a match. Record a baseline, apply the COD26 FPS preset, then replay the same route to compare temperatures, load and frame times.

[![Overview with live CPU, GPU and memory charts and the COD26 preset](assets/overview.png)](assets/overview.png)

| 🌡️ Quick check | ⚡ Graphics |
| :--- | :--- |
| [![Quick check sensor summary](assets/check.png)](assets/check.png) | [![Graphics profiles and configuration editor](assets/graphics.png)](assets/graphics.png) |
| See averages and peaks while you play. Save a CSV before the next run. | Apply the FPS preset or preview individual settings with a manual profile. |

*Screenshots use sample readings. Select an image to enlarge it.*

## 🎮 Try it in one match

1. [Download **VOLT.exe**](https://github.com/OnlyCredit/VOLT/releases/latest/download/VOLT.exe) and open it on Windows x64. The executable is unsigned and includes the .NET runtime. Opening it leaves your settings alone.
2. In **Quick check**, start a 60-second recording. Play normally, then save the report. VOLT samples every two seconds without running a stress test.
3. Close COD26. Select **Apply FPS preset** on Overview. VOLT finds your settings file, backs it up, then updates matching entries. Your GPU, monitor, audio and input preferences stay intact.
4. Launch the game again and repeat the check. For average FPS and 1% lows, import frame-time CSVs in **Benchmarks**.

> [!IMPORTANT]
> The preset uncaps FPS, which can increase power use and heat. **Graphics → Restore graphics backup** undoes file edits. Windows session changes restore separately when VOLT closes. After a crash, open **Recovery**.

## 🧭 Find your tools

| Screen | What you can do |
| :--- | :--- |
| **Overview** | Watch system load and apply the [COD26 preset](FPS.txt). |
| **Session** | Review Game Mode, recording and power plan changes before applying them. |
| **Graphics** | Choose Competitive, Warzone, Balanced or Low memory. Preview edits or restore your backup. |
| **Network** | Check round-trip time, jitter and packet loss to a host you choose. |
| **Benchmarks** | Compare average FPS and 1% lows from saved frame times. |
| **Recovery** | Restore Windows settings after an interrupted session. |
| **Quick check** | Track available temperatures, clocks, GPU power, fan target and memory use. |

## 🔧 Details and troubleshooting


<details>
<summary><strong>Quick check</strong></summary>

Start a 60-second passive recording and play normally. Stop early or let it finish. Compare live values with run averages and peaks, then export a local CSV before starting another run. This measures system activity without rendering a synthetic workload. Use Benchmarks for frame-time CSV comparisons.

NVIDIA sensor data comes from the installed system NVML library on adapter 0. Fan target is a percentage, not measured RPM. GPU load falls back to Windows 3D activity. CPU temperature is the maximum available CPU reading from an existing Libre Hardware Monitor WMI provider. Missing readings are excluded from summaries. No driver installation or administrator access is requested.

</details>

<details>
<summary><strong>COD26 FPS preset</strong></summary>

Close the game, then select **Apply FPS preset** on Overview or Graphics. VOLT finds %LOCALAPPDATA%/Activision/Call of Duty/Players/s.1.0.cod26.txt and backs it up locally before editing. Restore from Graphics. If the game has never created this file, launch it once and exit.

The preset disables the FPS cap, sets the stored game/menu/background limits to 250/120/30 and adjusts effects, textures, shadows, motion blur and geometry. See FPS.txt for the exact allowlist. Only unique matching settings are edited. Hardware detection, GPU-specific features including DLSS, display settings, audio, input and unrelated preferences stay as they were. A previous full-file replacement requires your own original backup to recover lost preferences. This preset is independent of the four manual guides.

</details>

<details>
<summary><strong>First session</strong></summary>

1. Run VOLT.exe. This is an unsigned, self-contained .NET 8 WPF preview. Opening it leaves your settings alone.
2. Check **Overview** for system-wide CPU, RAM and busiest 3D engine readings. Missing counters display a dash. Load estimates are hints and cannot isolate the game.
3. In **Session**, review Game Mode, game capture and the optional High performance plan. A different power plan can increase power use. Windows changes are backed up before application. Keep VOLT open. Automatic recovery watches for cod.exe to appear and exit. Closing VOLT also restores changes from the current session. After a crash use **Recovery**.
4. In **Graphics**, close the game and choose a profile and the active settings file from %LOCALAPPDATA%/Activision/Call of Duty/Players or Documents/Call of Duty/players. Confirm the exact edits. Only the previewed keys change. Verify the result in game. Graphics changes persist until you use **Restore graphics backup** in Graphics. Cloud sync and game updates can overwrite them.
5. **Network** measures ICMP to a host you choose, defaulting to Cloudflare. **Benchmarks** imports single-process comma-delimited CSVs with at least 100 positive FrameTime or MsBetweenPresents values in milliseconds. Use decimal points and avoid embedded commas. Average FPS uses mean frame time. The 1% low uses mean frame time of the slowest 1% rounded up.

</details>

<details>
<summary><strong>Scope and recovery</strong></summary>

The editor recognizes selected options.*.cst and s.*.txt / txt0 / txt1 layouts. It skips duplicate keys and unknown formats. It can disable depth of field and velocity blur and adjust selected shadow, tessellation, weather and volumetric settings when the file lists supported choices. For COD26, the optional DLSS control sets Maximum Performance and Transformer if DLSS is already selected and both choices are present. Other guide items are manual. No memory access, injection, driver changes or background process termination.

Local backups and comparison history live in `%LOCALAPPDATA%\OnlyCredit\VOLT`. Keep backups private. Only one graphics backup can be active. If a file changes externally, VOLT refuses to overwrite it. Preserve the newer file before manual recovery. The Original field in graphics.json contains the original bytes encoded as Base64.

Tested with synthetic settings and frame times. Live game compatibility and performance gains are unverified. Independent project, unaffiliated with Activision.

</details>

<details>
<summary><strong>Build on Windows</strong></summary>

With the .NET 8 SDK installed, run `dotnet publish -c Release -o dist`. Running `dist\VOLT.exe --test` checks simulated Windows recovery, sample graphics edits, frame-time math and page layout. It writes a demo preview.png in the working directory. The file round trip is skipped while cod.exe is running.

</details>

---

**OnlyCredit**　 ·　 [PingDiff for Windows](https://github.com/OnlyCredit/PingDiff)　 ·　 [Download VOLT](https://github.com/OnlyCredit/VOLT/releases/latest/download/VOLT.exe)
