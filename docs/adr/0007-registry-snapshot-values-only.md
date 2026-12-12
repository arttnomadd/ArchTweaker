# ADR-0007: Registry snapshots hold only the values an apply touches

Status: accepted · Date: 2026-11-16

## Context

Before each apply (and each Tuning assistant run), ArchTweaker saves a .reg snapshot in
`ProgramData\ArchTweaker\snapshots`. Up to 3.31.0, it ran `reg.exe export` on each key that the apply touched.
`reg export` copies the key with all its subkeys. So a value directly under `HKLM\SYSTEM\CurrentControlSet\Control`
saved about 30 MB. Change history read all of the newest snapshot each time it opened, and this took seconds.

## Decision

- A snapshot lists only the values that the apply touches. ArchTweaker reads them with RegistryKey and writes them
  with `RegText.Line`.
- For a value that did not exist, the snapshot has `"name"=-`. When you import the snapshot, the value goes away again.
- A key that did not exist is only a comment. A snapshot never has `[-key]`, so an import can never delete a key
  with all that is under it.
- Change history reads only the keys that it shows. It keeps a parsed snapshot while its file stays the same, and it
  loads in the background.
- One time, at the first start of 3.32, ArchTweaker deletes the snapshots larger than 1 MB. Undo uses the journal
  (ADR-0002), not the snapshots.

## Alternatives considered

- **Keep `reg export`, parse faster:** each apply still puts 30 MB on the disk. Also, to restore such a file puts
  back a full subtree, not only what the apply changed.
- **No snapshots, only the journal:** the user can no longer double-click a snapshot to restore it without
  ArchTweaker.

## Consequences

- A snapshot is a few KB. A double-click on it restores exactly the values that the apply changed.
- A snapshot no longer shows the other values under the same key.
