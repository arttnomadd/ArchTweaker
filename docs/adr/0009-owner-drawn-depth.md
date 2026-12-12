# ADR-0009: Depth from derived tokens and one surface painter; buttons drawn by the app

**Date**: 2026-11-16
**Status**: accepted
**Deciders**: Archie

## Context

The app looked flat:
- each card, tile and row was a filled rectangle with a border,
- the buttons were WinForms flat buttons,
- coloured edge stripes showed the state.

Eleven colour schemes, custom accents and High Contrast must all continue to work. The pages set their colours from
`Theme` tokens.

## Decision

- `Theme.Derive()` makes the depth tokens (`Line`, `Raised`, `Hi`, `ShadowA`, `AccentSoft`, `AccentInk`) from the
  active colours. It runs after each colour change (scheme, High Contrast, `Preview` restore). No scheme table gets
  larger.
- `Gfx.Surface` is the one painter for raised surfaces. It draws a stacked soft shadow, the fill, a light top edge
  (dark schemes only) and a hairline.
- `FocusButton` draws itself (UserPaint) from the colours that `Theme.Btn`, `Primary` or `Lead` already set. So every
  button changes, and no page needs a change. Pages that give a button a new colour continue to work.
- Read-out numbers use `Theme.Num` (Bahnschrift, which comes with Windows). It has a fallback when a face does not
  have the style.

## Alternatives Considered

- **A new colour for raised surfaces in each scheme:** 11 tables to extend and test. Also seams, where child controls
  use `Panel`.
- **A third-party control library:** it breaks the one small exe and the C# 5 / .NET 4.5 build.

## Consequences

- Positive: one place sets the depth. All schemes and High Contrast follow it. Buttons get real hover and press states.
- Negative: WinForms still draws a button that has an image. No such button exists today.
- Risk: owner-drawn buttons must keep the focus cues and the disabled contrast. `FocusButton` draws the 2 px focus ring.
