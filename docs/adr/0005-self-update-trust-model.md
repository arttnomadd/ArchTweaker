# ADR-0005: Self-update trust — https + allowlist + fail-closed SHA-256; Authenticode deferred

**Date**: 2026-11-04
**Status**: accepted, extended by [ADR-0008](0008-signed-update-manifest.md) (signed manifest)
**Deciders**: Archie

## Context

Self-update downloads an executable and runs it with administrator rights. Without care, it is the feature with the
highest risk in the app. Each of these can let an attacker run any code as administrator:
- a changed manifest,
- a registry override that a user without administrator rights can write,
- a temp path that an attacker can guess.

## Decision

- The manifest and the download must use **https** to a host on the **allowlist**.
- The manifest URL override is in **HKLM** (administrators only), not in HKCU.
- A **missing SHA-256 stops the update** (fail closed).
- The version text must match `^\d+(\.\d+){0,3}$` before ArchTweaker uses it in a path.
- The staging files get random names under ProgramData. A `.bak` copy stays, and ArchTweaker puts it back if the swap
  fails.
- Full Authenticode signing of the exe **waits**. It needs a code-signing certificate from the maintainer.

## Alternatives Considered

### Alternative 1: No self-update (the user downloads by hand)
- **Pros**: nothing to attack in an update.
- **Cons**: users who don't download again never get the fixes.
- **Why not**: the project ships releases often. Old installs are the bigger risk in practice.

### Alternative 2: Trust the manifest and its hash as they come (no host, scheme or version checks)
- **Pros**: simpler.
- **Cons**: a hash from the same unsigned source proves nothing. The version and the URL become ways to inject a path.
- **Why not**: the security review found exactly this kind of bug.

## Consequences

### Positive
- These common attacks no longer work:
  - an HKCU redirect,
  - an http downgrade,
  - an install without a hash,
  - a version with path traversal,
  - a temp file swap (TOCTOU).

### Negative
- ArchTweaker still trusts the manifest source on first use, until the exe has an Authenticode signature.

### Risks
- An attacker who controls the allowed host or repository can still serve a bad exe with a matching hash.
  Authenticode signing prevents this, and it is the next step.
