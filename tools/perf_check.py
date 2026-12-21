#!/usr/bin/env python3
"""Compares the speed of two ArchTweaker builds on this PC and fails when the new one is more than 20 % worse.

Usage (Windows, elevated): python tools/perf_check.py old.exe new.exe [--runs 7] [--out DIR] [--pages]
Each run starts the exe with "/trace exit", which writes a timeline and closes after 15 seconds. The first run of each exe
does not count: it writes the list of methods that the next start compiles early. Both builds run on the same PC, so the
speed of the PC does not matter. A time must also be 40 ms worse to fail, so noise on a short step does not.
--pages also times every page switch (both builds must know "/trace pages").
"""
import argparse
import glob
import os
import re
import shutil
import statistics
import subprocess
import sys

TRACES = os.path.join(os.environ.get("ProgramData", r"C:\ProgramData"), "ArchTweaker", "trace-*.txt")


def p95(v):
    v = sorted(v)
    return v[min(len(v) - 1, int(round(0.95 * (len(v) - 1))))]


def run(exe, out, n, pages):
    before = set(glob.glob(TRACES))
    subprocess.run([exe, "/trace", "exit"] + (["pages"] if pages else []), env=dict(os.environ, ARCHTWEAKER_NO_WIZARD="1"), timeout=180)
    new = sorted(set(glob.glob(TRACES)) - before)
    if not new:
        sys.exit("no trace written by " + exe)
    with open(new[-1], encoding="utf-8-sig") as f:
        text = f.read()
    shutil.move(new[-1], os.path.join(out, "%s-%02d.txt" % (os.path.splitext(os.path.basename(exe))[0], n)))
    return text


def read(text):
    r, last, tools = {}, 0, 0
    for line in text.splitlines():
        m = re.match(r"\s*(\d+) ms  ── (.*)", line)
        if m:
            at, what = int(m.group(1)), m.group(2)
            if what == "window: constructor":
                r["window starts, ms"] = at
            elif what == "first paint":
                r["first paint, ms"] = at
            elif what == "all tweak states read":
                r.setdefault("all tweak states read, ms", at)
            elif what == "+15 s":
                r["programs started in 15 s"] = tools
                if last:
                    r["last Windows tool done, ms"] = last
            continue
        m = re.match(r"\s*(\d+) ms  (UI|bg) ", line)
        if m:
            tools += 1
            if "programs started in 15 s" not in r:
                last = max(last, int(m.group(1)))
            continue
        m = re.match(r"\s*([\d.]+) (?:ms|MB)  (longest wait|CPU time|private memory)", line)
        if m:
            r[{"l": "longest UI wait, ms", "C": "idle CPU in 5 s, ms", "p": "private memory, MB"}[m.group(2)[0]]] = float(m.group(1))
        m = re.match(r"\s*([\d.]+) ms  page (.*), visit (\d)", line)
        if m:
            r["page %s, visit %s, ms" % (m.group(2), m.group(3))] = float(m.group(1))
    return r


def main():
    a = argparse.ArgumentParser()
    a.add_argument("old")
    a.add_argument("new")
    a.add_argument("--runs", type=int, default=7)
    a.add_argument("--out", default="out/perf")
    a.add_argument("--pages", action="store_true")
    a = a.parse_args()
    os.makedirs(a.out, exist_ok=True)
    data = []
    for exe in (a.old, a.new):
        exe = os.path.abspath(exe)
        run(exe, a.out, 0, False)
        rows = [read(run(exe, a.out, i + 1, a.pages)) for i in range(a.runs)]
        d = {}
        for r in rows:
            for k, v in r.items():
                d.setdefault(k, []).append(v)
        d["exe size, KB"] = [os.path.getsize(exe) // 1024]
        data.append(d)
    old, new = data
    table = ["| | Old median | Old p95 | New median | New p95 | |", "|---|---:|---:|---:|---:|---|"]
    failed = []
    for k in new:
        n, o = statistics.median(new[k]), statistics.median(old[k]) if k in old else None
        # memory and size have no noise to allow for; idle CPU is close to 0, so a percentage says nothing
        slack = 0 if k.startswith(("exe", "private", "programs")) else 40
        bad = o is not None and n > o * 1.2 and n - o > slack
        if bad:
            failed.append(k)
        table.append("| %s | %s | %s | %.0f | %.0f | %s |" % (k, "-" if o is None else "%.0f" % o, "-" if o is None else "%.0f" % p95(old[k]), n, p95(new[k]), "WORSE" if bad else ""))
    text = "### Speed, old build against new build (%d runs each)\n\n%s\n" % (a.runs, "\n".join(table))
    sys.stdout.reconfigure(encoding="utf-8")
    print(text)
    for f in (os.path.join(a.out, "summary.md"), os.environ.get("GITHUB_STEP_SUMMARY")):
        if f:
            with open(f, "a", encoding="utf-8") as h:
                h.write(text)
    if failed:
        sys.exit("More than 20 % worse: " + ", ".join(failed))


main()
