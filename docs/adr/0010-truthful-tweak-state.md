# ADR-0010: Four tweak states; a failed read is never "applied"

**Date**: 2026-12-21
**Status**: accepted
**Deciders**: Archie

## Context

Each op had one check, `IsOn()`, that gave true or false. Some ops gave true when they could not find their target:
- a power setting that the app could not read,
- a scheduled task or a service that is not on the PC,
- a device list that was empty, or that the app could not read,
- an NVIDIA setting that the driver does not have.

So a tweak could show as applied when nothing was changed. In 3.53.1, a wrong power setting name had this result
for many versions. The self-test did not find it, because it skips a tweak that is "already applied".

## Decision

- Each op has `Read(out why)`. It gives `On`, `Off`, `Absent` or `Unknown`, and a reason for the last two.
  `Absent` means that this PC does not have the target. `Unknown` means that the app could not read it.
- `Tweak.ReadState` combines the ops. One `Off` op gives `NotApplied`. Else one `Unknown` op gives `Unknown`. Else,
  if no op is `On`, the result is `NotOnThisPc`. Else the result is `Applied`. An `Absent` op does not change the
  result when other ops are on.
- `IsApplied()` is true only for `Applied`.
- A tweak that is `NotOnThisPc` is unavailable (`Applicable` is false) and the row shows the reason. The state reader
  uses `FitsThisWindows`, so a later read can make the tweak available again.
- A tweak that is `Unknown` shows an "Unknown" chip and the reason. The drift guard does not apply it again. The
  self-test reports it as a FAIL.
- `PowerCache.WhyMissing` tells "Windows does not have this setting" (`Absent`) from "the app could not read it"
  (`Unknown`). A name that the app does not know is `Unknown`.

## Alternatives Considered

- **Change `IsOn()` to false for every missing target:** then a tweak with one missing task among five never shows
  as applied. The user cannot fix that.
- **A nullable bool:** it cannot tell "this PC does not have it" from "the read failed", and the two need different
  actions.

## Consequences

- Positive: the green switch means that the app read the change. Tests check the rules, the catalog names, and the
  exact 3.53.1 case.
- Negative: `IsOn()` stays for the self-test details and the preview. New op types must override `Read` (a test
  checks this).
- Risk: a tweak whose services or tasks are all missing on a PC is now unavailable there, not "applied".
