# ADR-0008: Signed update manifest (RSA-3072, key built into the exe)

**Date**: 2026-11-16
**Status**: accepted (completes the "next step" of ADR-0005 without a paid certificate)
**Deciders**: Archie

## Context

ADR-0005 made the self-update fail closed on https, an allowed host and a SHA-256. But the hash comes from the same
unsigned manifest as the download link. So it proves only that the download arrived complete. Whoever can change
latest.json can also pick the exe, and ArchTweaker runs it as administrator. These people can change latest.json:
- an attacker with control of the GitHub account,
- the owner of a repository with a similar name,
- the owner of the account in the default manifest URL, if the maintainer does not own it.

The tweak overlay has the same root of trust.

## Decision

- The manifest must have `sig`: an RSA-3072, PKCS#1 v1.5, SHA-256 signature made with the private key of the maintainer.
- The exe holds only the public key (`Updater.PublicKeyXml`). The private key never goes into the repository,
  a release, the zip or CI.
- The signed text has a fixed form (`Updater.SignedText`):
  - the first line is `archtweaker-manifest-v1`,
  - then one line for each of `version, serial, url, sha256, notes, overlay, overlay_sha256`,
  - a missing field is an empty line.
- The parser is strict:
  - keys are case-sensitive and must start an object member,
  - a key that shows two times counts as missing,
  - a value with `\`, a quote or a control character does not match.

  So ArchTweaker uses exactly the text that the signature covers.
- `serial` is signed. It must not be lower than the highest serial that this PC saw
  (`HKLM\Software\ArchTweaker\Update\LastSerial`). So an attacker can't send an old signed manifest again to roll back
  an update offer or an overlay.
- `Check` sets `UpdateInfo.Verified` only after the signature and the serial pass. `Download` refuses all else.
  `OverlayInfo` refuses an unsigned or older manifest.
- `tools/sign_manifest.py` (no extra packages) writes and verifies a signed manifest. Before it writes, it checks
  these items:
  - the key size,
  - that the key matches the public key in the exe (`--pub-xml`),
  - the host allowlist,
  - its own signature.

## Alternatives Considered

### Authenticode signing of the exe
- **Pros**: Windows shows the publisher, and SmartScreen gives the exe a reputation.
- **Cons**: it needs a paid certificate. The CI step exists, but it has no certificate.
- **Why not now**: it is still a good addition for later. It does not replace this decision, because the manifest and
  the overlay need their own trust.

### Pin the GitHub account only
- **Why not**: if an attacker takes the account, or the URL has a typo, the attacker can still run code as administrator.

## Consequences

### Positive
- ArchTweaker refuses a changed manifest (link, hash, version, notes, overlay), on any host.

### Negative
- Each release needs a run of `sign_manifest.py` with the private key. If latest.json has no signature, every install
  refuses it.
- If the maintainer loses the private key, a new key is necessary. Users must then download a new exe by hand,
  because old exes trust only the old key.
- This happened one time: the 3.38.2 key got lost, and 3.42.1 ships a new key. Users of 3.38.2–3.42.0 install 3.42.1
  by hand. A unit test (PublishedManifest_VerifiesWithTheBuiltInKey) now fails in two cases:
  - latest.json does not verify with the key in the exe,
  - latest.json does not offer the current version.

### Risks
- If the private key leaks, an attacker controls the update channel. Keep the key offline, with a backup.
