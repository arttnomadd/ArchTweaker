# ADR-0004: Registry scanner limited to dead uninstall/App Paths refs (no CLSID, no defrag)

**Date**: 2026-11-03
**Status**: deprecated (2026-11-06, v2.7.3: we removed the registry scan, because it found too little)
**Deciders**: Archie

## Context

"Registry cleaners" often break Windows. They delete keys that they think nobody uses, for example COM servers for
installs on demand and shell extensions. ArchTweaker wanted a useful registry scan that is not one of those tools.

## Decision

- Scan only two kinds of entries, with a clear signal and a low risk:
  - **Uninstall** entries where the install folder *and* the uninstaller are missing.
  - **App Paths** entries where the target `.exe` is missing.
- Skip Microsoft and MSI entries, and anything on a drive that is not connected.
- Each removal exports a `.reg` backup first, and Undo can put it back.
- Do **not** clean CLSID, InprocServer32 or shell extensions.
- Do **not** "defrag" or compact the registry.

## Alternatives Considered

### Alternative 1: Full registry clean (CLSID, file associations, MUICache, shared DLLs…)
- **Pros**: removes more entries, like the commercial cleaners.
- **Cons**: many false finds. It breaks COM on demand and the shell integration.
- **Why not**: the risk is high and the benefit is low. "More entries removed" is no real gain for the user.

### Alternative 2: Defragment the registry hives offline
- **Pros**: can make a large hive smaller.
- **Cons**: it can't run live, and it can't be undone. A failed compaction can corrupt a hive.
- **Why not**: it breaks the exact-undo promise (ADR-0002). We keep it out on purpose.

## Consequences

### Positive
- The scan removes only entries that point at nothing.
- Undo can put back every removal. This matches the trust model of the product.

### Negative
- The scan leaves "clutter" that other cleaners remove. This is on purpose.

### Risks
- The scan can misjudge a path without quotes, or a path on a drive that is not connected. Correct path parsing and a
  check that the drive is ready prevent this (2.0.1).
