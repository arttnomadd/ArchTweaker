# ADR-0001: Build with Mono `mcs` against .NET Framework 4.5 reference assemblies + call audit

**Date**: 2026-10-31
**Status**: accepted
**Deciders**: Archie

## Context

ArchTweaker ships as one Windows `.exe`, but we build it on Linux. An exe compiled with the Mono class libraries
crashed on real Windows with `Method not found` (for example `String.TrimStart()`). The cause: Mono has API overloads
that .NET Framework 4.5 does not have. Windows 10 and 11 come with .NET Framework 4.5.

## Decision

- Compile with the Mono `mcs` compiler at `-langversion:5`.
- Use the **.NET Framework 4.5 reference assemblies** (`/usr/lib/mono/4.5-api`) with `-nostdlib -noconfig`.
- Run an `ikdasm` audit. It stops the build when a call goes to an overload that only Mono or .NET Core has.

## Alternatives Considered

### Alternative 1: Build against the Mono libraries
- **Pros**: the simplest command.
- **Cons**: the exe calls methods that Windows .NET Framework does not have.
- **Why not**: users got `Method not found` crashes.

### Alternative 2: Build on Windows with MSBuild or csc
- **Pros**: native, no reference assemblies to manage.
- **Cons**: needs a Windows build host, and we had none.
- **Why not**: we develop and build the project on Linux.

## Consequences

### Positive
- The exe uses only APIs that stock Windows 10 and 11 have. Users install no runtime.
- The audit finds a regression at build time. It found `Split(char,…)` and `Stack<T>`, for example.

### Negative
- Only C# 5 language features: no string interpolation, no `?.`, no pattern variables.
- Contributors must know the list of overloads that they can't use.

### Risks
- A new overload that only Mono has can get in. The `ikdasm` audit in `build-win.sh` stops it.
