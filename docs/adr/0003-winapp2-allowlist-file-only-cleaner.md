# ADR-0003: Deep clean — allowlisted cache roots, file-rules only, traversal rejected

**Date**: 2026-11-03 (hardened 2026-11-04)
**Status**: accepted
**Deciders**: Archie

## Context

Deep clean uses the community Winapp2 ruleset (about 3,700 apps), which it downloads at run time. Nobody signs this
ruleset, and anyone can change it. To run it as administrator is dangerous for two reasons:
- A bad rule can delete any file.
- A `..` segment or a wide root path can go outside the cache folder.

## Decision

- ArchTweaker uses only **FileKey (file)** rules, never registry keys.
- It makes each path canonical. The path must be **under an allowlist** of cache roots: LocalAppData, AppData,
  LocalLow, Temp, ProgramData, Public, Program Files. The Windows folder, the user document folders and drive roots
  are never on the list.
- It rejects any rule that contains `..`.
- It does not follow junctions or symbolic links.
- Masks must match exactly, and ArchTweaker obeys the `ExcludeKey` rules.

## Alternatives Considered

### Alternative 1: Use the full Winapp2 ruleset (files and registry) with a simple root blocklist
- **Pros**: cleans more, like CCleaner.
- **Cons**: an exact-match blocklist is easy to get around (`..`, subfolders of user data). Registry deletes are riskier.
- **Why not**: it is not safe to run an untrusted ruleset with administrator rights.

### Alternative 2: Ship a fixed ruleset that we checked
- **Pros**: no untrusted download.
- **Cons**: it gets old, it is large, and it needs licence work and maintenance.
- **Why not**: a download at run time with strict guards stays current without trust in its content.

## Consequences

### Positive
- A bad rule can delete nothing outside the cache allowlist, also when it runs as SYSTEM.
- No need for the Recycle Bin. The user reviews the measured list first.

### Negative
- Deep clean misses leftovers outside the allowed roots. This is on purpose.
- ArchTweaker trusts the `master`-branch ruleset on first use. It limits the size and checks the content. To pin a
  commit is a future improvement.

### Risks
- A real app that keeps its cache in an unusual root gets no clean. We accept this for safety.
