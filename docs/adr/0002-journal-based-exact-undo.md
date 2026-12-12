# ADR-0002: Journal-based exact-undo for every change

**Date**: 2026-10-31
**Status**: accepted
**Deciders**: Archie

## Context

A tweaker changes registry values, services, scheduled tasks, power plans and boot flags. It is safe only if it can
put each change back to the *exact* state that the user had before. A general "Windows default" is not enough,
because it can be different from what the user had.

## Decision

- Each operation writes the old state to a journal before it applies the change.
- A registry delete exports a `.reg` backup first.
- "Undo everything" does these steps in order:
  1. It puts back the changes outside the registry that ArchTweaker made (power plan, bcdedit, tasks, commands).
  2. It replays the registry journal.
  3. It removes the hosts block and clears the history.

## Alternatives Considered

### Alternative 1: System Restore only
- **Pros**: part of Windows, no own code.
- **Cons**: one big step, the user can turn it off, not per tweak, slow.
- **Why not**: it can't undo one change or one session. (ArchTweaker still offers a restore point as a second
  safety step.)

### Alternative 2: Write the "Windows default" values on revert
- **Pros**: simpler, no journal.
- **Cons**: the "default" can be different from the value that the user had.
- **Why not**: it is not an exact undo. It can change a behaviour that the user needs.

## Consequences

### Positive
- Exact undo for each tweak and each session. This is the main promise of the product.
- A delete can be undone from the exported `.reg`. The delete stops if the export fails (see 2.0.1).

### Negative
- Each operation type must save the old state and put it back. Each feature needs more code.

### Risks
- A missing journal entry leaves a change that Undo can't put back. To prevent this, every delete goes through
  `DeleteTreeBackedUp`, and ArchTweaker makes sure that the export wrote.
