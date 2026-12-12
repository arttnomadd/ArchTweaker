# Screenshots for README.md, taken on real Windows (Mono on Linux has no Segoe icon fonts).
# Run by .github/workflows/screenshots.yml; the PNGs go to e2e/artifacts/readme/.
import os, time, pytest
from test_smoke import _nav

OUT = os.path.join(os.path.dirname(__file__), "artifacts", "readme")

# README file name -> sidebar page
SHOTS = [
    ("tweaks.png", "Gaming"),
    ("tuning-assistant.png", "Tuning assistant"),
    ("hosts-blocker.png", "Hosts blocker"),
    ("home.png", "Home"),   # last: by now every tweak's state is read, so the score and chain are filled in
]


@pytest.mark.readme_shots
def test_readme_screenshots(app):
    os.makedirs(OUT, exist_ok=True)
    try:
        app.maximize()
    except Exception:
        pass
    for fname, page in SHOTS:
        if page != "Home":
            assert _nav(app, page) == page
        else:
            _nav(app, page)
        time.sleep(20 if page == "Home" else 4)   # let live tiles and lists finish loading
        img = app.capture_as_image()
        # 3.51.1: the window rectangle includes the invisible 8 px resize border, which showed as a black frame and a
        # grey strip at the bottom of every README picture
        b = 8
        img = img.crop((b, b, img.width - b, img.height - b))
        img.save(os.path.join(OUT, fname))
        assert os.path.getsize(os.path.join(OUT, fname)) > 10000
