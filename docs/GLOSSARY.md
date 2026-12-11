# ArchTweaker glossary

ArchTweaker writes its English text in the style of ASD-STE100 (Simplified Technical English). The most important
rule here is **one word, one meaning**: the same thing always has the same name, so the text and its translations stay
clear. `tools/ste_check.py` checks the rules below; the words it replaces are in `tools/ste_terms.tsv`.

## Words with one meaning

| Use | For | Don't use |
|---|---|---|
| **Turn off / Turn on** | a Windows feature, setting or behaviour ("Turn off Copilot") | Disable / Enable for a feature |
| **Disable / Enable** | only a device, a service, a scheduled task, a startup entry, or a command or value name (`disabledynamictick`) | — |
| **Remove** | take something out of a list, a menu or the PC (an app, a ghost device, a menu entry) | — |
| **Delete** | destroy data for good (files, registry values, a saved run) | Remove, when the data is gone for good |
| **Restart** | Windows or the PC starts again | Reboot |
| **PC** | the computer | Computer (except when quoting a Windows label) |
| **App** | a Store (UWP) app, or ArchTweaker itself | — |
| **Program** | a desktop program, or any running process | App, for a desktop program |
| **Can** | something that is possible | May |
| **Apply** | make the ticked changes | Execute, run (for tweaks) |
| **Undo** | put back what ArchTweaker changed | Rollback |

Text in quotes is a Windows label or a value name and keeps Windows' own words ('Allow the computer to turn off this
device to save power', 'Reboot to BIOS/UEFI').

## Spelling

ArchTweaker uses British spelling: colour, behaviour, minimise, maximise, prioritise, optimisation. A Windows or vendor
name keeps its own spelling ("Optimizations for windowed games", "Delivery Optimization", "Optimize drives", Intel
Graphics Command Center). The ArchTweaker names "Customize" and "Optimize safely" also stay as they are, because
saved settings and the translations use them. The TERM rule in `tools/ste_check.py` finds American spellings.

## Sentences

- An instruction starts with a verb and has at most 20 words. Other sentences have at most 25 words.
- Active voice: "ArchTweaker deletes the run", not "the run is deleted".
- One idea per sentence: no semicolons between sentences, no "e.g.", "i.e." or "etc.".
- At most 6 sentences in a paragraph.

## Warnings

A warning starts with the instruction, then gives the reason: "Read what a tweak can break before you apply it. Each
tweak here turns off a protection…".

## Noun clusters

Avoid four or more nouns in a row: "latency tolerances for NVMe power-state changes", not "NVMe power-state
transition latency tolerances". `python tools/ste_check.py --nouns --list` lists possible clusters; it is a hint for a
person to read, not a rule the build enforces.

## What the check covers

- Every English text in the app (the keys of `lang/ru.tsv`): `python tools/ste_check.py --max 0`.
- `README.md` and the newest section of `docs/CHANGELOG.md`: `python tools/ste_check.py --docs README.md docs/CHANGELOG.md --max 0`.
- Tweak titles: a title that starts with "Disable" must change a service, a scheduled task or a device
  (`CatalogTests.TweakTitles_DisableOnlyForServicesTasksDevices`).

Both checks run in CI.
