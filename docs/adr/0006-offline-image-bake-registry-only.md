# ADR-0006: Bake into ISO writes only registry values and service start types into the offline image

Status: accepted · Date: 2026-11-13

## Context

3.19 adds Bake into ISO. It writes the chosen tweaks into a copy of a Windows setup ISO, so a new install starts
tuned. An offline image has no running services, no task scheduler, no power manager and no devices. Many tweaks run
commands (bcdedit, powercfg, PowerShell). Others change scheduled tasks, power plans, devices or the NVIDIA profile.
None of that can happen offline.

## Decision

- A tweak can go into the image only when each of its operations is one of these:
  - a registry value (VOp),
  - an added key (KeyAddOp),
  - a service start type (SvcOp).

  It must also have no commands and no built-in action (`IsoBake.Unbakeable`).
- How the hives map:
  - HKLM\SOFTWARE and HKLM\SYSTEM go to the SOFTWARE and SYSTEM hives of the image. CurrentControlSet goes to the
    control set in Select\Current of the image.
  - HKCU goes to Users\Default\NTUSER.DAT, so every new account gets the value.
  - HKCR goes to SOFTWARE\Classes.
  - ArchTweaker refuses any other hive.
- The writes go to hives that `reg load` opened, with plain RegistryKey calls, not through `Reg.Set`. They change the
  image, not this PC, so they must not go into the undo journal (ADR-0002).
- No first-boot script (SetupComplete.cmd) for the other tweaks. It would make changes on hardware that ArchTweaker
  never saw, with no journal to undo them.
- oscdimg.exe builds the ISO. It comes from the Windows ADK path, or from a copy that the user put in the
  ProgramData\ArchTweaker\bin folder, which only administrators can write. This is the same trust rule as for
  PresentMon (ADR-0005). Without oscdimg.exe, the result is a folder.
- After `dism /Mount-Wim`, each failure unloads the hives and runs `/Unmount-Wim /Discard`.
- ArchTweaker deletes the work folder only after it wrote the ISO. It deletes only a folder that this run made.

## Consequences

On a tuned PC, fewer tweaks can go into the image than the PC has applied. The page lists the applied tweaks that
stay out, and why. On the installed system, the baked tweaks show as applied, because their values are there. Their
Undo writes the Windows defaults, because no journal entry from before exists.
