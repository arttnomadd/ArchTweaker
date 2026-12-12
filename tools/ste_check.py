#!/usr/bin/env python3
"""Check the app's English UI text and the repository documents against main ASD-STE100 writing rules.

Reads the English keys of lang/ru.tsv (every string the app shows).
Rules checked (a practical subset of ASD-STE100, not the full dictionary):
  LEN   procedural sentence (starts with a verb) > 20 words, other sentence > 25 words
  PASS  passive voice ("is set", "are removed")
  WORD  common unapproved word, with the approved word to use
  SEMI  semicolon joins two sentences
  ABBR  "e.g.", "i.e.", "etc."
  PARA  paragraph with more than 6 sentences
  TERM  a word the project glossary replaces (tools/ste_terms.tsv, explained in docs/GLOSSARY.md); text in
        quotes is skipped, because it quotes a Windows label or a value name
Advisory, not counted (3.49): --nouns lists runs of 4 or more nouns in a row (noun clusters, STE rule 2.2).

Usage: python3 tools/ste_check.py [--list] [--max N] [--nouns] [--docs FILE ... | --repo]
  --docs   check these Markdown files instead of the UI text (for docs/CHANGELOG.md, only the newest section)
  --repo   check every document of the repository (3.52): README.md, CLAUDE.md, docs/*.md, docs/adr/*.md, e2e/README.md
Exit code 1 when the count of findings is more than --max (default: no limit).
"""
import os, re, sys

UNAPPROVED = {
    "utilize": "use", "utilise": "use", "ensure": "make sure", "via": "through",
    "prior to": "before", "approximately": "about", "obtain": "get",
    "require": "need", "requires": "needs", "required": "necessary",
    "commence": "start", "terminate": "stop", "sufficient": "enough",
    "additional": "more", "numerous": "many", "attempt": "try",
    "attempts": "tries", "perform": "do", "performs": "does",
    "currently": "now", "in order to": "to", "subsequently": "then",
    "in addition": "also", "whilst": "while", "regarding": "about",
}

PASSIVE = re.compile(
    r"\b(is|are|was|were|be|been|being|gets|get)\s+(?:\w+ly\s+|not\s+)?"
    r"(\w+ed|set|put|shown|known|done|made|given|taken|kept|left|lost|built|run|"
    r"read|written|broken|hidden|cut|sent|found|held|seen|turned)\b",
    re.I)
# Words that look like participles but act as adjectives (state, not action).
NOT_PASSIVE = {"enabled", "disabled", "allowed", "needed", "used", "signed",
               "connected", "installed", "supported", "limited", "advanced",
               "detailed", "experienced", "interested", "required", "selected",
               "applied", "ticked", "locked", "paused", "covered", "excluded",
               "undocumented", "configured", "preferred", "blocked", "compressed",
               "set", "left", "done", "known", "shown", "turned", "loaded",
               "logged", "unchanged", "changed", "reverted", "fixed", "hidden",
               "missing", "broken", "running", "armed", "ready",
               "unsigned", "unknown", "signalled"}
def load_terms():
    """tools/ste_terms.tsv: regex of the word to avoid <TAB> word to use <TAB> why"""
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "ste_terms.tsv")
    out = []
    for line in open(path, encoding="utf-8").read().split("\n"):
        if not line.strip() or line.startswith("#"):
            continue
        parts = line.split("\t")
        out.append((re.compile(r"\b(?:" + parts[0] + r")\b", re.I), parts[1] if len(parts) > 1 else ""))
    return out


TERMS = load_terms()
QUOTED = re.compile(r"'[^']*'|\"[^\"]*\"|“[^”]*”|‘[^’]*’|`[^`]*`")
# small words that end a noun cluster: articles, prepositions, conjunctions, pronouns and very common verbs
STOP = set("""a an the of to in on at for from by with without and or but not no nor as if then than that this these those
it its it's is are was were be been being has have had do does did can could will would must may might shall should
you your we our they their he she his her i me my us them who whom which what when where why how all any each every
some more most less least only also too very so such into onto over under after before up down out off about again
there here while until because both either neither one two three per via plus just still even ever never always
turns turn sets set runs run keeps keep stops stop makes make gets get uses use shows show opens open""".split())
NOUN_RUN = 4


def noun_runs(s):
    """runs of NOUN_RUN or more lowercase words in a row that are not small words, verbs or adverbs"""
    runs, cur = [], []
    for w in re.findall(r"[A-Za-z][A-Za-z0-9-]*|[^\sA-Za-z]+", QUOTED.sub(" '' ", s)):
        lw = w.lower()
        ok = w[0].isalpha() and w[0].islower() and lw not in STOP and not lw.endswith(("ed", "ing", "ly"))
        if ok:
            cur.append(w)
            continue
        if len(cur) >= NOUN_RUN:
            runs.append(" ".join(cur))
        cur = []
    if len(cur) >= NOUN_RUN:
        runs.append(" ".join(cur))
    return runs


VERB_START = re.compile(r"^\W*(Click|Pick|Select|Open|Run|Restart|Turn|Set|Use|Make|Close|Press|"
                        r"Check|Tick|Untick|Choose|Type|Enter|Save|Load|Copy|Add|Remove|Delete|Install|"
                        r"Update|Wait|Try|Do|Keep|Leave|Apply|Revert|Undo|Find|Go|Start|Stop|Plug|Unplug|"
                        r"Disable|Enable|Read|Write|Put|Move|Reboot|Sign|Log)\b")


def unescape(s):
    return s.replace("\\n", "\n").replace("\\r", "").replace("\\t", "\t").replace("\\\\", "\\")


def sentences(par):
    par = re.sub(r"\b(e\.g|i\.e|etc|vs|approx)\.", lambda m: m.group(0).replace(".", "․"), par)
    return [s.strip() for s in re.split(r"(?<=[.!?])\s+(?=[A-Z0-9\"“(«'+≈`])", par) if s.strip()]


def words(s):
    return [w for w in re.split(r"\s+", s) if re.search(r"[A-Za-z0-9]", w)]


def check(text):
    out = []
    for par in re.split(r"\n+", unescape(text)):
        ss = sentences(par)
        if len(ss) > 6:
            out.append(("PARA", "%d sentences in one paragraph" % len(ss)))
        for s in ss:
            w = words(s)
            lim = 20 if VERB_START.match(s) else 25
            if len(w) > lim:
                out.append(("LEN", "%d words (max %d): %s" % (len(w), lim, s)))
            plain = QUOTED.sub(" ", s)   # quoted text is a Windows label or an example of what not to write
            for m in PASSIVE.finditer(plain):
                if m.group(2).lower() in NOT_PASSIVE and m.group(1).lower() in ("is", "are", "was", "were", "be"):
                    continue
                out.append(("PASS", "'%s': %s" % (m.group(0), s)))
            low = plain.lower()
            for bad, good in UNAPPROVED.items():
                m2 = re.search(r"\b" + re.escape(bad) + r"\b", low)
                # A capitalised word mid-sentence is a name (for example the "Required" diagnostic level).
                if m2 and not (m2.start() > 0 and s[m2.start()].isupper()):
                    out.append(("WORD", "'%s' -> '%s': %s" % (bad, good, s)))
            if ";" in s and len(w) > 8:
                out.append(("SEMI", s))
            if re.search(r"\b(e․g|i․e|etc)․", plain):
                out.append(("ABBR", s.replace("․", ".")))
            for rx, good in TERMS:
                m3 = rx.search(plain)
                # a capitalised word mid-sentence is a name (for example a menu label)
                # a one-word text is a label or a Windows name (the "Computer" device class), not a sentence
                if m3 and len(w) > 1 and not (m3.start() > 0 and plain[m3.start()].isupper()):
                    out.append(("TERM", "'%s' -> '%s': %s" % (m3.group(0), good, s)))
            if "--nouns" in sys.argv:
                for r in noun_runs(s):
                    out.append(("NOUN", "'%s': %s" % (r, s)))
    return out


def doc_texts(path):
    """Markdown as plain lines: no code blocks, tables, headings or link targets. For CHANGELOG.md only the newest
    version section, so old release notes don't have to be rewritten."""
    text = open(path, encoding="utf-8").read()
    if os.path.basename(path).upper() == "CHANGELOG.MD":
        parts = re.split(r"(?m)^## ", text)
        text = parts[1] if len(parts) > 1 else text
    text = re.sub(r"```.*?```", "", text, flags=re.S)
    text = re.sub(r"<!--.*?-->", "", text, flags=re.S)
    # 3.52: a paragraph or a list item wrapped over several lines is one text, so a long sentence that runs across
    # a line break still counts as one sentence
    out, cur = [], []
    def flush():
        if cur:
            line = " ".join(cur)
            line = re.sub(r"\]\([^)]*\)", "]", line)          # [text](url) -> [text]
            line = re.sub(r"`[^`]*`", "`code`", line)        # inline code is one word, not prose
            out.append(line.replace("**", ""))
            del cur[:]
    for line in text.split("\n"):
        s = line.strip()
        if not s or line.startswith(("#", "|", "![")) or line.startswith("    ") and not cur:
            flush()
            continue
        item = re.match(r"^\s*(?:[-*]|\d+\.)\s+", line)
        if item:
            flush()
            s = line[item.end():].strip()
        cur.append(s)
    flush()
    return out


def repo_docs():
    """3.52: the documents of the repository. docs/TWEAKS.md comes from the catalog, and the UI check covers its words."""
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    names = ["README.md", "CLAUDE.md", "e2e/README.md"]
    for d in ("docs", "docs/adr"):
        names += sorted(d + "/" + f for f in os.listdir(os.path.join(root, d)) if f.endswith(".md") and f != "TWEAKS.md")
    return [os.path.join(root, n) for n in names]


def main():
    if "--repo" in sys.argv:
        keys = [t for f in repo_docs() for t in doc_texts(f)]
    elif "--docs" in sys.argv:
        files = []
        for a in sys.argv[sys.argv.index("--docs") + 1:]:
            if a.startswith("--"):
                break   # the file list ends at the next option (for example --max N)
            files.append(a)
        keys = [t for f in files for t in doc_texts(f)]
    else:
        keys = [l.split("\t", 1)[0] for l in open("lang/ru.tsv", encoding="utf-8").read().split("\n") if "\t" in l]
    counts, found = {}, []
    for k in keys:
        for rule, msg in check(k):
            if rule != "NOUN":   # advisory only
                counts[rule] = counts.get(rule, 0) + 1
            found.append((rule, msg))
    if "--list" in sys.argv:
        for rule, msg in found:
            print(rule + "\t" + msg.replace("\n", " "))
    total = sum(counts.values())
    print("STE check: %d strings, %d findings %s" % (len(keys), total,
          " ".join("%s=%d" % kv for kv in sorted(counts.items()))))
    if "--max" in sys.argv:
        limit = int(sys.argv[sys.argv.index("--max") + 1])
        if total > limit:
            sys.exit(1)


if __name__ == "__main__":
    main()
