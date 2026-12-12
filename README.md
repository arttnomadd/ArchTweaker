# ArchTweaker 3.52.0

ArchTweaker is a Windows 10/11 tweaker for maximum performance and the lowest latency. It measures what each change does on your PC. It can undo each change exactly.

**Why ArchTweaker:**
- It measures, it does not promise. Do an A/B test of a tweak on your PC. Keep the tweak only if the PC is faster.
- It can undo each change exactly.
- It works offline. You need no account.
- It is one small program (about 6 MB) in five languages.
- It shows the risk and the evidence for each tweak.

ArchTweaker has eight theme presets, dark and light (Teal is the default). It is in English, Russian, German, Spanish and Italian.

**Free for everyone.** You need no internet connection, no account and no registration. Download the exe and start it.

**Tell us what you think.** Open an [issue](https://github.com/arttnomadd/ArchTweaker/issues/new) for a bug, an idea or a tweak that you want.

![Home on Windows: health score, latency chain, this PC right now and quick actions](docs/screenshots/home.png)

## Download
Get `ArchTweaker.exe` from the [latest release](https://github.com/arttnomadd/ArchTweaker/releases/latest). Each release also has a zip with the full source and a `SHA256SUMS.txt`, so you can check the file you downloaded:
```
certutil -hashfile ArchTweaker.exe SHA256
```

**Run:** start `ArchTweaker.exe`. It asks for administrator rights. It is one file, and you do not install it.
ArchTweaker keeps its data, backups and reports in `C:\ProgramData\ArchTweaker\`.

**Requirements:**
- Windows 10 or 11 (x64) and an administrator account.
- .NET Framework 4.5 or later. Windows 10 1903 and later, and Windows 11, come with 4.8.
- No internet connection. ArchTweaker uses the internet only to check for updates, to download hosts lists and to download PresentMon (optional).

SmartScreen can show a warning for a new program without a signature. Click **More info → Run anyway**, or build the exe yourself from this source (see [Build](#build)).

- **What changed in each version:** [docs/CHANGELOG.md](docs/CHANGELOG.md) (also in the app: View → What's new).
- **Every tweak with its expected gain:** [docs/TWEAKS.md](docs/TWEAKS.md) (293 tweaks).
- **Design rules:** [docs/DESIGN.md](docs/DESIGN.md). **Architecture decisions:** [docs/adr/](docs/adr/).

## Features
- **293 tweaks in 15 categories.** Each tweak reads its real state from the PC. It shows its risk, what it can break and its expected gain. You can undo it exactly.
- **A measured result on each row.** After an A/B test, a tweak shows "Proven", "No gain here" or "Worse here" for this PC. "Optimize safely" undoes the tweaks that did not help.
- **Measure before you keep a tweak.** Use Latency (DPC/ISR), Benchmark with 1 % lows (PresentMon), the A/B test and the Tuning assistant. The Tuning assistant keeps a tweak only when a Welch's t-test shows a gain of 1 % or more on your PC.
- **Stutter finder.** While a game runs, it records each frame, each long driver delay, each new program and the CPU and disk load on one clock. Then it shows each slow frame with its cause ("NVIDIA graphics driver held a CPU for 2.1 ms").
- **Why is my PC slow right now?** One click on Home starts a check of 2 seconds. It looks at the CPU, memory, disk, Windows Update, Defender scans, power plan and CPU speed. The result is up to five short sentences. Each sentence has a link to the page that fixes the problem.
- **Live overlay.** A small box in a corner of the screen shows FPS, 1 % low, DPC/ISR time, interrupts per second and timer resolution. Your clicks go through the box (Ctrl+Shift+F10).
- **Tuners (Pro).** Interrupt tuner (MSI mode, affinity, priority), Power tuner (A/B tests of power-plan values) and Tune everything.
- **PC advisor and Hardware audit.** They find what makes this PC slower: RAM below its rated speed, the PCIe link, BIOS settings, drivers, overlays.
- **Cleanup and apps.**
  - Cleanup deletes files only in an allowlist of safe paths. Deep clean, Disk space and Uninstaller are also here.
  - Store apps show a risk badge (Safe, Caution, Keep).
  - Startup, Services and Scheduled tasks. You can undo each change to a task exactly, and ArchTweaker never deletes a task.
- **Windows tools.**
  - Customize changes the taskbar, File Explorer, menu and key settings. You can undo each change.
  - Hosts blocker uses block lists that people keep current (StevenBlack, HaGeZi, AdAway and more), and shows their dates.
  - Context menu, Drivers and Power settings.
  - Bake into ISO writes registry tweaks into a Windows image offline.
- **Drift guard.** Windows Update or a driver can set an applied tweak back. Then a bar tells you, and one click applies the tweak again.
- **Five languages and eight theme presets.** English, Russian, German, Spanish and Italian. Dark and light presets (Ctrl+Shift+L changes between dark and light).
- **Keys.** Ctrl+F finds a tweak on all pages. Ctrl+K finds a page. Alt+Left, Alt+Right or the back button of the mouse go to the previous or next page.

![A tweak page: each row shows what it changes, what it can break and the expected gain](docs/screenshots/tweaks.png)

## Lite and Pro
**Lite** is the default. It shows only safe tweaks and the pages for every day. **Pro** adds the advanced, experimental and Danger zone tweaks, and the expert tools (tuners, A/B test, services, drivers, ISO). Before Pro starts, you must read a short disclaimer. You can protect Pro with a PIN. The switch is at the bottom of the sidebar.

## Sidebar
| Section | Pages |
|---|---|
| Home | Latency chain, live vitals, Optimize safely |
| Tweaks | 15 categories: Privacy, Windows AI, Interface, Explorer & Context Menu, System, Responsiveness, Gaming, Power Plan, Input & Latency, GPU & Devices, Internet & Network, Hardening, Tasks & Services, Command tweaks, Danger zone (Pro) |
| Diagnostics | PC advisor, System scan, Hardware audit, System info, Boot times |
| Measure & test | Latency, Benchmark, Stutter finder, Measure, A/B test (Pro), Live overlay, Mouse polling |
| Tune (Pro) | Tuning assistant, Interrupt tuner, Power tuner, Tune everything |
| History | What changed, Results, Change history |
| Clean & apps | Cleanup, Deep clean (Pro), Disk space, Uninstaller, Apps (UWP) (Pro), Startup, Scheduled tasks (Pro), Services (Pro) |
| Windows tools | Customize, Power settings (Pro), Context menu, Hosts blocker (Pro), Drivers (Pro), Bake into ISO (Pro) |
| Tools & backup | Restore point, recovery kit, profiles, drivers export, repairs, Pro tools |
| Settings | Language, theme presets, notification area icon, Lite / Pro mode and PIN, What's new, tour |

To find a page, use the box at the top of the sidebar, or Ctrl+K. To find a tweak, use the search box at the top of the window, or Ctrl+F.

## What to expect
Most tweaks give 0–3 % each. For 1440p/240 Hz games, these changes give the largest and most reliable gains:
1. The Power Plan category: EPP 0, Aggressive boost, no core parking, PCIe and USB power saving off.
2. HAGS, Game Mode, Game DVR off, and Optimizations for windowed games.
3. Timer resolution, together with dynamic tick off.
4. XMP or EXPO on in the BIOS. System info compares the configured RAM speed with the rated speed.
5. Fewer background services and tasks.

A tweak with the risk **moderate** or **advanced** has a cost: more heat, less security or a missing feature. The details panel tells you which.
*Turn off CPU idle states* can **lower** the boost clocks of modern CPUs. Do a benchmark before you keep it.

## How it works
- **A switch that is on shows an applied tweak.** Each row reads its current state from the registry, the services, the tasks or the power plan.
- Set the switches, then click **Apply** (Ctrl+Enter) and confirm in the review dialog. ArchTweaker first reverts, then applies in catalog order. So it makes the power plan before it changes the settings of that plan.
- Before the first apply, ArchTweaker makes a restore point. Its journal keeps each original registry value.
- **Undo everything** first reverts the changes outside the registry (power plan, commands, tasks, timer service, hosts block). Then it puts back each registry value exactly.
- **Undo last apply** reverts only the last group of changes.
- A tweak for a device or a power-plan setting keeps the old value of that device or setting. When you turn the tweak off, it puts that value back.
- Drift guard: a Windows update, a driver or another program can set an applied tweak back. Then a bar tells you, and "Re-apply them" applies the tweak again.

## Command line
```
ArchTweaker.exe /preset Gaming | /preset Auto | /hostsupdate | /apply profile.atp | /clean | /undo   [/silent]
```

![Hosts blocker: maintained block lists, their size and dates, allowlist and a domain check](docs/screenshots/hosts-blocker.png)

## Updates
**Tools & backup → Check for updates** reads [`latest.json`](latest.json) from this repository. The file has an RSA-3072 (SHA-256) signature. The app holds only the public key. It refuses a manifest with a bad signature, an older serial or a download address outside GitHub. Then it checks the SHA-256 of the downloaded exe before it replaces itself. Details: [ADR-0005](docs/adr/0005-self-update-trust-model.md) and [ADR-0008](docs/adr/0008-signed-update-manifest.md).

## Safety
- The journal keeps the original value of every registry change. **Undo everything** restores it exactly ([ADR-0002](docs/adr/0002-journal-based-exact-undo.md)).
- ArchTweaker makes a Windows restore point before the first apply.
- Before it deletes a registry key, ArchTweaker exports it to a `.reg` file. If the export fails, it deletes nothing.
- The cleaner deletes only files on an allowlist of known-safe paths ([ADR-0003](docs/adr/0003-winapp2-allowlist-file-only-cleaner.md)).
- Lite mode hides every tweak above "safe". Pro shows a disclaimer first and can have a PIN.

## Build
**On Windows:** run `build.bat`. It uses the C# compiler that comes with Windows (.NET Framework 4). You do not need an SDK. The exe goes to `out\ArchTweaker.exe`.

**On Linux (Mono):**
```sh
bash tools/build-win.sh 3.52.0.0 out/ArchTweaker.exe   # compiles against the .NET 4.5 reference assemblies, then audits the IL
sh tools/run-tests.sh                                   # unit tests, must end "N passed, 0 failed"
```
The code is C# 5, so the compiler that comes with Windows can build it ([ADR-0001](docs/adr/0001-mono-build-against-dotnet45-refs.md)). CI builds and tests on Windows Server 2022 and 2025 ([.github/workflows/windows.yml](.github/workflows/windows.yml)).

## Project layout
| Folder | What is in it |
|---|---|
| `src/App` | Start-up, command line, self-update |
| `src/Core`, `src/Safety` | Registry journal, undo, restore points, shell runner |
| `src/Catalog` | Every tweak, grouped by category, with its expected gain |
| `src/Measure`, `src/Power`, `src/Hardware`, `src/Network` | Benchmarks, latency, tuners, device and power code |
| `src/Cleanup`, `src/Iso`, `src/Modes` | Cleaner, hosts blocker, Bake into ISO, Lite/Pro |
| `src/Ui` | Window, pages and owner-drawn controls |
| `src/Generated` | Changelog and translated text, made by `tools/gen_*.py` |
| `Tests`, `e2e` | Unit tests (Mono or Windows) and Windows UI tests (pywinauto) |
| `lang` | Translations (`ru.tsv`, `de.tsv`, `es.tsv`, `it.tsv`) |
| `docs` | Changelog, tweak list, design rules, ADRs, screenshots |
| `tools` | Build, tests, signer, generators |

## Translations
The app has English, Russian (Русский), German (Deutsch), Spanish (Español) and Italian (Italiano). If ArchTweaker has a table for your display language, it starts in that language. Settings → Language changes it. To add your language, see [docs/TRANSLATING.md](docs/TRANSLATING.md). You add one table file and change no code.

## Credits
Several device, power-plan and registry tweaks come from the WinSux scripts by FR33THY (MIT License). ArchTweaker writes each one again, with live detection and an exact undo. Research sources: Microsoft power-settings and StorNVMe power documentation, Intel Wi-Fi roaming guidance, djdallmann/GamingPCSetup, valleyofdoom/PC-Tuning, Blur Busters forums, heise/Neowin (native NVMe).

## Notes
- A command tweak runs one time, when you apply it. Its switch shows what ArchTweaker applied.
- Defender can report the hosts blocker as HostsFileHijack. Defender does this for each hosts file that blocks Microsoft domains.
- Before 'Turn off Defender real-time protection' can work, you must turn off Tamper Protection.
- Undo cannot bring back removed apps or cleaned files.
- Log: `C:\ProgramData\ArchTweaker\archtweaker.log`
