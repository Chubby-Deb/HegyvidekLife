"""Check every «» quote in assembly_notes.md against the caption files (joined lines, within 150 s)."""
import re, sys, pathlib
T = pathlib.Path.home() / ".gemini/antigravity/Projects/HegyvidekSims/docs/literature/transcripts"
NOTES = pathlib.Path(__file__).with_name("assembly_notes.md")
WINDOW = 150

def secs(ts):
    h, m, s = map(int, ts.split(":"))
    return h * 3600 + m * 60 + s

caps = {}
for vid in ("wjGsVPMLGg4", "OMtquTsbzFg"):
    lines = []
    for line in (T / f"{vid}_transcript.txt").read_text(encoding="utf-8").splitlines():
        m = re.match(r"\[(\d\d:\d\d:\d\d)\] ?(.*)", line)
        if m:
            lines.append((secs(m.group(1)), m.group(2).strip()))
    caps[vid] = lines

def found(vid, ts, text):
    window = " ".join(x for t, x in caps[vid] if abs(t - ts) <= WINDOW)
    return text in " ".join(window.split())

ok = bad = 0
for n, line in enumerate(NOTES.read_text(encoding="utf-8").splitlines(), 1):
    tokens = re.finditer(r"`(wjGsVPMLGg4|OMtquTsbzFg) \[(\d\d:\d\d:\d\d)\]`|«(.*?)»", line)
    vid = ts = None
    for tok in tokens:
        if tok.group(1):
            vid, ts = tok.group(1), secs(tok.group(2))
            continue
        if vid is None:
            continue
        for part in tok.group(3).split("[…]"):
            part = " ".join(part.split())
            if not part:
                continue
            if found(vid, ts, part):
                ok += 1
            else:
                bad += 1
                print(f"FAIL line {n}: {vid} {tok.group(3)[:60]!r} part {part[:50]!r}")
print(f"RESULT: {ok} quote parts verified, {bad} failures")
sys.exit(1 if bad else 0)
