# ArchTweaker glossary

ArchTweaker writes its English text in the style of ASD-STE100 (Simplified Technical English). The app text and the
repository documents use the same rules. The most important rule is **one word, one meaning**. The same thing always
has the same name, so the text and its translations stay clear. `tools/ste_check.py` checks the rules below, and
`tools/ste_terms.tsv` lists the words that it replaces.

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

Text in quotes is a Windows label, a value name or an example. It keeps its own words, for example 'Allow the computer
to turn off this device to save power' and 'Reboot to BIOS/UEFI'. The check skips quoted text.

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
transition latency tolerances". `python tools/ste_check.py --nouns --list` lists possible clusters. The list is a hint for a
person to read, not a rule that stops the build.

## What the check covers

- Every English text in the app (the keys of `lang/ru.tsv`): `python tools/ste_check.py --max 0`.
- The repository documents: `python tools/ste_check.py --repo --max 0`. These are `README.md`, `CLAUDE.md`, the
  newest section of `docs/CHANGELOG.md`, the other documents in `docs/` and `docs/adr/`, and `e2e/README.md`. The older
  CHANGELOG sections keep the text of their release. `docs/TWEAKS.md` comes from the catalog, and the app text check covers
  its words.
- Tweak titles: a title that starts with "Disable" must change a service, a scheduled task or a device
  (`CatalogTests.TweakTitles_DisableOnlyForServicesTasksDevices`).

Both checks run in CI.
