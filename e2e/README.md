# ArchTweaker E2E (Windows desktop)

These tests start the real `ArchTweaker.exe` and use **pywinauto** over Windows UI Automation. They open every
sidebar page and check that the app stays alive and responsive.

## Why these tests exist

The unit tests (`../Tests/`) check the logic without a window. These tests check what the unit tests can't: the
WinForms window builds, and every page opens on a real Windows PC.

## Requirements

- **Windows 10 or 11.** These tests can't run on Linux or macOS.
- Python 3.8 or later.
- An **elevated** terminal. The ArchTweaker manifest asks for administrator rights, so start pytest from an
  administrator shell. If you don't, the window never opens.

```bat
pip install -r requirements.txt
```

## Run

```bat
set APP_PATH=C:\path\to\ArchTweaker.exe
pytest -m smoke
```

The HTML report and the screenshots of failures go to `e2e\artifacts\`.

## Test groups (markers)

| Marker | What it does |
|---|---|
| `smoke` | Opens the window, every page in `PAGES` (49 pages), the command palette and Settings. Checks the screen-reader names and the arrow keys in the sidebar. |
| `vm` | Applies the Recommended preset, then uses Undo everything. It changes the PC, so it runs only when `AT_E2E_APPLY=1` is set on a throwaway VM. |
| `ru` | Checks the Russian interface. Run it with `AT_LANG=ru`. |
| `layout` | Opens every page and checks that no text is cut off. Run it once for each `AT_LANG`. |
| `lite` | Starts in Lite mode. The other tests start in Pro mode, so every page exists. |
| `first_run` | Starts with the first-run setup guide. |
| `readme_shots` | Saves the README screenshots (`.github/workflows/screenshots.yml`). |

The tests find controls by `AccessibleName` (WinForms gives it to UI Automation as the AutomationId). Each sidebar
item has its page name, and the header has `pageTitle`. Give a control an `AccessibleName` when a new test must
find it. The `PAGES` list must match the sidebar: the unit test `UiTests.E2ePageList_MatchesTheSidebar` checks this.

## CI

`.github/workflows/windows.yml` runs on `windows-2022` and `windows-2025` at each push. The hosted runners have
administrator rights. After the build and the unit tests, it runs these groups in order: `smoke`, `ru`, `layout` (one
run for each language) and `vm`.
