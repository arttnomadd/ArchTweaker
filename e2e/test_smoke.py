# ArchTweaker E2E smoke tests. Navigate every page and confirm the app stays alive and responsive.
# Locators use the UIA AutomationId, which WinForms takes from Control.Name: nav items set Name to their page name,
# and the header label exposes AutomationId "pageTitle". The tests run in Pro mode (conftest), except those marked "lite".
import os
import time
import pytest

# Pages reachable from the sidebar (sections auto-expand on click), in sidebar order: Home, the tweak
# categories (Catalog.Categories), then the pages registered with AddNav in src/Ui/MainForm.cs.
# 3.35.1: a unit test (UiTests.E2ePageList_MatchesTheSidebar) fails when this list and the sidebar differ.
PAGES = [
    "Home", "Privacy", "Windows AI", "Interface", "Explorer & Context Menu", "System", "Responsiveness", "Gaming", "Power Plan",
    "Input & Latency", "GPU & Devices", "Internet & Network", "Hardening", "Tasks & Services", "Command tweaks",
    "Danger zone", "PC advisor", "System scan", "Hardware audit", "System info", "Boot times", "Latency",
    "Benchmark", "Stutter finder", "Measure", "A/B test", "Live overlay", "Mouse polling", "Tuning assistant", "Interrupt tuner",
    "Power tuner", "Tune everything", "What changed", "Results", "Change history", "Cleanup", "Deep clean",
    "Disk space", "Uninstaller", "Apps (UWP)", "Startup", "Scheduled tasks", "Services", "Customize", "Power settings", "Context menu",
    "Hosts blocker", "Drivers", "Bake into ISO",
]


# Pro-only pages (Mode.ProPages in src/Modes/LiteProMode.cs; a unit test keeps the two in step). Lite mode hides them.
PRO_PAGES = {
    "Tuning assistant", "Interrupt tuner", "Power tuner", "Tune everything", "A/B test", "Deep clean", "Services", "Apps (UWP)",
    "Scheduled tasks", "Power settings", "Hosts blocker", "Drivers", "Bake into ISO",
}


def _hidden_pro_page(win, name):
    """3.35.1: True only for a Pro-only page that this (Lite) session hides. Any other missing page fails the test."""
    return name in PRO_PAGES and not win.child_window(auto_id=name, control_type="TabItem").exists(timeout=3)


def _title(win, expected, timeout=15):
    """The header label's text, once it reads `expected` or the time is up."""
    title = win.child_window(auto_id="pageTitle")
    end = time.time() + timeout
    shown = title.window_text()
    while shown != expected and time.time() < end:
        time.sleep(0.25)
        shown = title.window_text()
    return shown


def _nav(win, name, timeout=60):
    """Open a sidebar page and return the header text.
    3.38.4: types the page name into the sidebar's "Find a page" box first. The filter shows matching items at the
    top of the sidebar, so the item is on screen even when its section is closed or scrolled away, and a real click
    lands on it. Waits while the sidebar is off (ArchTweaker busy), retries the click once, then clears the filter."""
    box = win.child_window(auto_id="findPage", control_type="Edit")
    box.wait("exists enabled", timeout=timeout)
    item = win.child_window(auto_id=name, control_type="TabItem")
    shown = None
    try:
        box.set_edit_text(name)
        item.wait("exists visible enabled", timeout=timeout)
        for _ in range(2):
            item.click_input()
            shown = _title(win, name)
            if shown == name:
                break
    finally:
        try:
            box.set_edit_text("")
        except Exception:
            pass
    return shown


def _dialog(win, title, timeout=30):
    """A dialog ArchTweaker opens. WinForms owned dialogs sit under the main window in UI Automation,
    not under the desktop, so look in both places."""
    from pywinauto import Desktop
    end = time.time() + timeout
    while time.time() < end:
        for spec in (win.child_window(title=title, control_type="Window"), Desktop(backend="uia").window(title=title)):
            try:
                if spec.exists(timeout=0.5):
                    return spec
            except Exception:
                pass
        time.sleep(0.5)
    raise AssertionError("dialog '%s' did not open" % title)


@pytest.mark.smoke
def test_window_opens(app):
    # Arrange/Act: fixture launched it. Assert: the window is visible and titled.
    assert app.is_visible()
    assert "ArchTweaker" in app.window_text()


@pytest.mark.smoke
@pytest.mark.parametrize("page", PAGES)
def test_each_page_opens_without_crashing(app, page):
    if _hidden_pro_page(app, page):
        pytest.skip("'%s' is a Pro-only page; this session is in Lite mode" % page)
    # Act
    shown = _nav(app, page)
    # Assert: the header updated to this page, and the window is still responsive.
    assert shown == page, "header should read '%s', got '%s'" % (page, shown)
    assert app.is_visible(), "window should remain open after navigating to %s" % page


@pytest.mark.smoke
@pytest.mark.timeout(900)   # 3.38.4: ~45 pages at a few seconds each; the 120 s default stopped the whole run
def test_full_navigation_sweep_leaves_app_alive(app):
    # Act: visit every page in sequence.
    for page in PAGES:
        if not _hidden_pro_page(app, page):
            _nav(app, page)
    # Assert: no crash across the whole sweep.
    assert app.is_visible()
    assert "ArchTweaker" in app.window_text()


@pytest.mark.smoke
def test_controls_expose_names_to_screen_readers(app):
    # Assert: the 2.5 accessibility pass named the top-bar inputs and the View menu button (3.1: theme moved into View).
    for name in ("Search all tweaks", "Preset", "View options", "Pages"):
        # found_index: a combo box and its inner list can share the name
        assert app.child_window(title=name, found_index=0).exists(timeout=5), "missing accessible name: %s" % name
    # the tweak filter tabs are on tweak pages only
    _nav(app, "Privacy")
    assert app.child_window(title="Show tweaks").exists(timeout=10), "missing accessible name: Show tweaks"


@pytest.mark.smoke
def test_sidebar_arrow_keys_move_focus(app):
    # Arrange: focus the first sidebar entry.
    home = app.child_window(title="Home", control_type="TabItem")
    home.set_focus()
    # Act
    home.type_keys("{DOWN}")
    # Assert: focus left "Home" and stayed inside the sidebar.
    assert not home.has_keyboard_focus(), "Down should move focus to the next sidebar entry"


@pytest.mark.smoke
@pytest.mark.parametrize("page", ["A/B test", "Latency", "What changed"])
def test_more_pages_open(app, page):
    # Act: open a page added in 2.7 from the sidebar. Assert: the page title follows.
    assert _nav(app, page) == page


@pytest.mark.smoke
# 3.39: keyboard focus on a hosted CI VM is not reliable (Ctrl+K lost, or keys typed before the palette opened).
# The ranking is a unit test (UiTests.Palette_RanksExactPageFirst); this keyboard check runs on real desktops.
@pytest.mark.skipif(os.environ.get("CI") == "true", reason="keyboard focus is unreliable on hosted CI VMs; ranking is unit-tested")
def test_command_palette_opens_and_navigates(app):
    # Act: Ctrl+K, type a page name, Enter.
    # 3.38.4: a real click on the page title first, so the keys reach ArchTweaker and not Windows search
    app.child_window(auto_id="pageTitle").click_input()
    app.type_keys("^k")
    # 3.39: wait for the palette's box and type into it, so no key is lost while it opens
    box = _dialog(app, "Command palette", timeout=10).child_window(title="Type a page, tweak or action", control_type="Edit")
    box.wait("exists visible", timeout=10)
    # 3.39: real keystrokes once the box is there. set_edit_text did not reach the palette's filter, and
    # box.type_keys focuses the box again first, which closed the palette (it closes when it loses focus)
    from pywinauto import keyboard
    keyboard.send_keys("Disk{SPACE}space", pause=0.05)
    time.sleep(0.8)
    keyboard.send_keys("{ENTER}")
    # Assert
    assert _title(app, "Disk space") == "Disk space"


@pytest.mark.smoke
def test_settings_page_has_language_and_scheme(app):
    # 3.38.4: language and colour scheme live on Settings (Tools & backup no longer has them)
    assert _nav(app, "Settings") == "Settings"
    assert app.child_window(title="Language", found_index=0).exists(timeout=10)
    assert app.child_window(title="Theme presets", found_index=0).exists(timeout=10)   # 3.51: was "Colour scheme"


# ---- opt-in: changes the PC. CI sets AT_E2E_APPLY=1 on its throwaway VM. ----
import os
APPLY = os.environ.get("AT_E2E_APPLY") == "1"


@pytest.mark.vm
@pytest.mark.timeout(900)
@pytest.mark.skipif(not APPLY, reason="changes the PC: set AT_E2E_APPLY=1 on a throwaway VM")
def test_apply_safe_preset_then_undo_everything(app):
    from pywinauto import Desktop
    # Arrange: pick the Recommended preset and select its tweaks.
    preset = app.child_window(title="Preset", control_type="ComboBox")
    preset.select("Recommended")
    app.child_window(title="Select preset", control_type="Button").click_input()
    # Act 1: apply through the review dialog (no restore point on CI).
    rp = app.child_window(title="Restore point first", control_type="CheckBox")
    if rp.get_toggle_state() == 1:
        rp.click_input()
    # 3.39: the preset ticks its tweaks once their states are read (in the background); wait for "Apply N changes"
    apply_btn = app.child_window(auto_id="applyChanges", control_type="Button")
    end = time.time() + 180
    # 3.44: the button shows only while changes are pending
    def ready():
        try:
            return apply_btn.exists(timeout=0) and apply_btn.window_text().startswith("Apply ")
        except Exception:
            return False
    while time.time() < end and not ready():
        time.sleep(1)
    assert ready(), "the preset ticked nothing (no Apply button)"
    # 3.50: a click while the bottom bar re-lays out can miss; click again once before giving up
    apply_btn.click_input()
    try:
        review = _dialog(app, "Review changes", timeout=15)
    except AssertionError:
        apply_btn.click_input()
        review = _dialog(app, "Review changes")
    review.child_window(title_re=r"Apply \d+ changes?", control_type="Button").click_input()
    app.child_window(title="Undo last apply", control_type="Button").wait("enabled", timeout=300)
    # Act 2: undo everything.
    app.child_window(title="Undo everything", control_type="Button").click_input()
    # 3.39: the confirmation is a dialog owned by the main window; UI Automation lists it under the window
    # (or at the top level). Find its "Undo everything" button, not the one on the main window.
    pid = app.element_info.process_id
    confirm = None
    end = time.time() + 30
    while confirm is None and time.time() < end:
        roots = list(app.children(control_type="Window")) + [w for w in Desktop(backend="uia").windows(process=pid) if w.handle != app.handle]
        for w in roots:
            hits = [b for b in w.descendants(control_type="Button") if b.window_text() == "Undo everything"]
            if hits:
                confirm = hits[0]
                break
        if confirm is None:
            time.sleep(0.5)
    assert confirm is not None, "the Undo everything confirmation did not open"
    confirm.click_input()
    # Assert: the app is still alive and nothing is pending (3.44: the Apply button hides when nothing is pending).
    app.child_window(auto_id="applyChanges", control_type="Button").wait_not("visible", timeout=300)
    app.child_window(title="Undo everything", control_type="Button").wait("enabled", timeout=300)
    assert app.is_visible()


@pytest.mark.ru
@pytest.mark.skipif(os.environ.get("AT_LANG") != "ru", reason="run with AT_LANG=ru")
def test_russian_interface(app):
    # The header shows the translated page name and the Tools page is reachable by its Russian name.
    title = app.child_window(auto_id="pageTitle")
    title.wait("visible", timeout=10)
    assert title.window_text() == "Главная"
    item = app.child_window(auto_id="Tools & backup", control_type="TabItem")   # the ID is the English page name
    item.wait("exists visible enabled", timeout=60)
    item.click_input()   # 3.39: pinned at the bottom of the sidebar, so always on screen
    assert _title(app, "Инструменты и бэкап") == "Инструменты и бэкап"


@pytest.mark.layout
@pytest.mark.timeout(300)
def test_layout_fits(app, request):
    """3.42: in the language AT_LANG (default English), no fixed-size label, button or check box cuts its text off.
    The app opens every page itself (ARCHTWEAKER_LAYOUT_AUDIT) and writes one line per cut-off text."""
    report = request.node.layout_report
    # Arrange / Act: the app writes the report about 3 s after start-up, once every page has been opened
    deadline = time.time() + 240
    while not os.path.exists(report) and time.time() < deadline:
        time.sleep(1)
    assert os.path.exists(report), "the layout audit wrote no report"
    with open(report, encoding="utf-8") as f:
        lines = f.read().splitlines()
    # keep a copy for the CI artifacts
    os.makedirs(os.path.join(os.path.dirname(__file__), "artifacts"), exist_ok=True)
    with open(os.path.join(os.path.dirname(__file__), "artifacts", "layout-%s.txt" % os.environ.get("AT_LANG", "en")), "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    # Assert
    assert " in 0 checked" not in lines[0], "the audit checked no controls: " + lines[0]
    # 3.46: "#" lines are counts; "no name:" lines are controls Narrator would read without a name
    clips = [l for l in lines[1:] if l.strip() and not l.startswith("#")]
    assert not clips, "%d text(s) cut off:\n%s" % (len(clips), "\n".join(clips))


def _menu_item(title, timeout=10):
    """A context-menu item: the menu is a top-level popup window, so look on the desktop."""
    from pywinauto import Desktop
    end = time.time() + timeout
    while time.time() < end:
        spec = Desktop(backend="uia").window(control_type="Menu").child_window(title=title, control_type="MenuItem")
        try:
            if spec.exists(timeout=0.5):
                return spec
        except Exception:
            pass
        time.sleep(0.3)
    return None


def _pick_from_menu(target, title):
    """Opens the item's context menu and picks its only entry: by name when UI Automation shows the menu,
    else with the keyboard (Down, Enter), as WinForms popup menus don't always appear in the UIA tree."""
    from pywinauto.keyboard import send_keys
    target.right_click_input()
    entry = _menu_item(title, timeout=4)
    if entry is not None:
        entry.click_input()
    else:
        send_keys("{DOWN}{ENTER}")


@pytest.mark.smoke
def test_pin_a_page_to_the_top_and_unpin_it(app):
    """3.42: right-click a sidebar page, Pin to the top: a copy shows under Home; Unpin removes it again."""
    import winreg
    try:
        # Arrange: the sidebar item, found through the page filter
        box = app.child_window(auto_id="findPage", control_type="Edit")
        box.wait("exists enabled", timeout=60)
        box.set_edit_text("Latency")
        item = app.child_window(auto_id="Latency", control_type="TabItem")
        item.wait("exists visible enabled", timeout=30)
        # Act: pin it
        _pick_from_menu(item, "Pin to the top")
        # Assert: the pinned copy exists, with its own ID
        pinned = app.child_window(auto_id="pin:Latency", control_type="TabItem")
        pinned.wait("exists", timeout=10)
        # Act: unpin from the copy
        box.set_edit_text("")
        pinned.wait("visible", timeout=10)
        _pick_from_menu(pinned, "Unpin from the top")
        # Assert
        pinned.wait_not("exists", timeout=10)
    finally:
        try:
            with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\ArchTweaker", 0, winreg.KEY_SET_VALUE) as k:
                winreg.DeleteValue(k, "PinnedPages")
        except OSError:
            pass


# ---- 3.2 ----
def _hkcu(name):
    import winreg
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\ArchTweaker") as k:
            return winreg.QueryValueEx(k, name)[0]
    except OSError:
        return None


@pytest.mark.smoke
@pytest.mark.first_run
def test_first_run_guide_can_be_skipped(app):
    # Arrange: SetupDone was cleared, so the guide opens over the main window.
    guide = _dialog(app, "Set up ArchTweaker", timeout=60)
    # Act
    guide.child_window(title="Skip setup", control_type="Button").click_input()
    # Assert: the guide closed, the choice is remembered and nothing was ticked.
    guide.wait_not("visible", timeout=10)
    assert _hkcu("SetupDone") == 1
    assert not app.child_window(auto_id="applyChanges", control_type="Button").exists(timeout=2), "nothing was ticked, so there is nothing to apply"


@pytest.mark.smoke
def test_tweak_page_opens_with_summary(app):
    # Act
    assert _nav(app, "Gaming") == "Gaming"
    # 3.39: the details panel only shows when the window is wide enough (side + 560 + panel, about 1,100 px)
    if app.rectangle().width() < 1150:
        pytest.skip("window too narrow for the details panel on this screen")
    # Assert: no tweak selected, so the details panel shows the page summary.
    assert app.child_window(title="PAGE SUMMARY").exists(timeout=10)


@pytest.mark.smoke
def test_idle_buttons_are_hidden(app):
    # Assert: nothing pending and nothing applied in this session: Discard has nothing to do.
    assert not app.child_window(title="Discard changes", control_type="Button").exists(timeout=2)
    # 3.44: with nothing pending the Apply button is hidden too; Undo everything stays
    assert not app.child_window(auto_id="applyChanges", control_type="Button").exists(timeout=2)
    assert app.child_window(title="Undo everything", control_type="Button").exists(timeout=5)


@pytest.mark.smoke
def test_arrow_keys_walk_the_tweak_list(app):
    # Arrange: focus the first tweak row on a page.
    assert _nav(app, "Privacy") == "Privacy"
    rows = app.descendants(control_type="CheckBox")
    rows = [r for r in rows if r.window_text() and r.window_text() != "Restore point first"]
    assert len(rows) >= 2, "expected tweak rows on Privacy"
    rows[0].set_focus()
    # Act
    rows[0].type_keys("{DOWN}")
    # Assert: focus moved to another row.
    assert not rows[0].has_keyboard_focus(), "Down should move to the next tweak"


@pytest.mark.smoke
def test_view_menu_has_its_options(app):
    from pywinauto import Desktop
    # Act: open the View menu (3.37: a left click opens the Appearance panel; right-click or the keyboard opens the menu)
    app.child_window(title="View options", control_type="Button").right_click_input()
    # 3.38.4: the drop-down is a top-level window of ArchTweaker's own process (found_index=0 found other menus)
    pid = app.element_info.process_id
    end = time.time() + 10
    names = set()
    while time.time() < end:
        names = set()
        for w in Desktop(backend="uia").windows(process=pid):
            for d in w.descendants(control_type="MenuItem"):
                names.add(d.window_text())
        for d in app.descendants(control_type="MenuItem"):
            names.add(d.window_text())
        if "Slim sidebar" in names:
            break
        time.sleep(0.5)
    # Assert (3.37: colour schemes, accents, text size and sorting are submenus; these are top-level items)
    for item in ("Switch dark / light", "Follow Windows theme", "Compact rows", "Slim sidebar"):
        assert item in names, "missing menu item: %s (found: %s)" % (item, sorted(names))
    from pywinauto import keyboard
    keyboard.send_keys("{ESC}")


@pytest.mark.smoke
def test_log_has_filter_and_support_copy(app):
    # Arrange: open the log if it is closed.
    show = app.child_window(title="Show log", control_type="Button")
    if show.exists(timeout=2):
        show.click_input()
    # Assert
    assert app.child_window(title="Show in log", control_type="ComboBox").exists(timeout=5)
    assert app.child_window(title="Copy for support", control_type="Button").exists(timeout=5)


@pytest.mark.smoke
def test_danger_zone_is_locked_and_asks_before_unlocking(app):
    # 3.4: the Danger zone opens locked; its unlock button opens a confirmation that "Keep locked" closes again.
    assert _nav(app, "Danger zone") == "Danger zone"
    unlock = app.child_window(title_re="Unlock for this session.*", control_type="Button")
    assert unlock.exists(timeout=10), "Danger zone banner shows the unlock button"
    unlock.click_input()
    gate = _dialog(app, "Unlock the Danger zone", timeout=10)
    gate.child_window(title="Keep locked", control_type="Button").click_input()
    assert app.child_window(title_re="Unlock for this session.*", control_type="Button").exists(timeout=5), "still locked"


@pytest.mark.smoke
@pytest.mark.lite
def test_lite_hides_pro_pages(app):
    # 3.38.4: Lite mode (the default for new users) shows the everyday pages only.
    assert _nav(app, "Cleanup") == "Cleanup"
    for page in ("Drivers", "Bake into ISO", "Danger zone", "Command tweaks"):
        assert not app.child_window(auto_id=page, control_type="TabItem").exists(timeout=2), page + " is hidden in Lite"


@pytest.mark.smoke
@pytest.mark.parametrize("button", ["Ghost devices…", "Network test (ping + jitter)"])
def test_new_tools_are_reachable(app, button):
    # 3.5: ghost devices (Drivers page) and the network test (Measure page) are one click away.
    page = "Drivers" if button.startswith("Ghost") else "Measure"
    assert _nav(app, page) == page
    assert app.child_window(title=button, control_type="Button").exists(timeout=10)
