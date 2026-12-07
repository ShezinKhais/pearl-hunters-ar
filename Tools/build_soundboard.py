"""Builds Docs/SoundBoard/index.html from the manifest written by Pearl Hunters > Export Sound Board.
Every game sound except the voice lines, playable in a browser, grouped by where it is heard."""
import html
import json
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from curate_sonniss import CLIPS  # noqa: E402

ROOT = os.path.join(os.path.dirname(__file__), "..", "Docs", "SoundBoard")
items = json.load(open(os.path.join(ROOT, "manifest.json"), encoding="utf-8"))

GROUPS = [
    ("Underwater world", ["UnderwaterAmbienceLoop", "BubblesLoop", "CreakLoop", "UnderwaterMusicLoop", "PortalEnter", "Teleport"]),
    ("Heritage moments", ["RopeTug", "WaterBurst", "BreathIn", "Gasp", "WoodKnock", "ShellOpen", "DrumHit", "NahmaLoop"]),
    ("The pearl chest", ["ChestUnlock", "ChestCreak", "ChestOpen", "CoinsSpill"]),
    ("The hunt in your room", ["ScanComplete", "ClueChimeLoop", "Pickup", "Release", "SocketSnap", "MapUnfold", "Combine", "Sparkle",
                               "PortalHumLoop", "PortalOpen", "HarbourLoop"]),
    ("Puzzle, quiz and results", ["CorrectTile", "WrongTile", "PuzzleSolved", "FactUnlock", "StarPop"]),
    ("Menus and music", ["UiClick", "UiHover", "UiBack", "PageTurn", "MenuMusicLoop", "GuideMurmur"]),
]

by_cue = {i["cue"]: i for i in items}
placed = {c for _, cues in GROUPS for c in cues}
extra = [i["cue"] for i in items if i["cue"] not in placed]
if extra:
    GROUPS.append(("Other", extra))

sonniss = sum(1 for i in items if i["kind"] == "sonniss")


def nice(cue):
    out = ""
    for ch in cue.replace("Loop", ""):
        out += (" " + ch) if ch.isupper() and out else ch
    return out


def source_label(i):
    if i["kind"] == "sonniss":
        orig = CLIPS.get(i["source"], (i["source"],))[0]
        return f'<span class="badge rec">Recording</span><span class="src">Sonniss GDC: {html.escape(os.path.splitext(orig)[0])}</span>'
    return '<span class="badge syn">Synthesised</span><span class="src">Generated in code (SynthKit)</span>'


rows = []
for title, cues in GROUPS:
    cards = []
    for cue in cues:
        i = by_cue.get(cue)
        if not i:
            continue
        loop = " loop" if i["loop"] else ""
        tag = '<span class="badge loop">Loop</span>' if i["loop"] else ""
        cards.append(f"""
      <article class="card">
        <div class="head"><h3>{html.escape(nice(cue))}</h3>{tag}</div>
        <p class="use">{html.escape(i["use"])}</p>
        <audio controls preload="none"{loop} src="{i["file"]}"></audio>
        <p class="meta">{source_label(i)}</p>
      </article>""")
    rows.append(f'<section><h2>{html.escape(title)}</h2><div class="grid">{"".join(cards)}</div></section>')

page = f"""<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Pearl Hunters Sound Board</title>
<style>
:root {{ --bg:#f6f1e7; --panel:#fffaf0; --ink:#1f2a33; --muted:#5d6b75; --line:#e3d8c3; --gold:#a8741a; --rec:#1f6f78; --syn:#7a5aa8; }}
@media (prefers-color-scheme: dark) {{ :root {{ --bg:#0b1a24; --panel:#112532; --ink:#f1ead9; --muted:#9fb3bf; --line:#22404f; --gold:#e2b55a; --rec:#4fc3b8; --syn:#b79be0; }} }}
* {{ box-sizing:border-box; }}
body {{ margin:0; background:var(--bg); color:var(--ink); font:15px/1.5 system-ui, -apple-system, "Segoe UI", sans-serif; }}
header {{ padding:32px 16px 8px; max-width:1100px; margin:auto; }}
h1 {{ margin:0 0 4px; font-size:28px; letter-spacing:.5px; }}
header p {{ margin:0; color:var(--muted); }}
main {{ max-width:1100px; margin:auto; padding:8px 16px 48px; }}
h2 {{ font-size:13px; text-transform:uppercase; letter-spacing:2px; color:var(--gold); margin:28px 0 12px; }}
.grid {{ display:grid; grid-template-columns:repeat(auto-fill, minmax(290px, 1fr)); gap:12px; }}
.card {{ background:var(--panel); border:1px solid var(--line); border-radius:10px; padding:14px; }}
.head {{ display:flex; align-items:center; gap:8px; }}
h3 {{ margin:0; font-size:16px; }}
.use {{ margin:4px 0 10px; color:var(--muted); font-size:14px; min-height:2.6em; }}
audio {{ width:100%; height:36px; }}
.meta {{ margin:8px 0 0; font-size:12px; color:var(--muted); display:flex; gap:8px; align-items:baseline; flex-wrap:wrap; }}
.badge {{ font-size:11px; font-weight:600; padding:1px 7px; border-radius:99px; border:1px solid currentColor; white-space:nowrap; }}
.rec {{ color:var(--rec); }} .syn {{ color:var(--syn); }} .loop {{ color:var(--gold); margin-left:auto; }}
.src {{ overflow-wrap:anywhere; }}
</style></head>
<body>
<header><h1>Pearl Hunters Sound Board</h1>
<p>{len(items)} game sounds, excluding the guide's voice lines. {sonniss} are real recordings from the Sonniss GDC 2023/2024 bundles; the rest are synthesised in code.</p></header>
<main>{"".join(rows)}</main>
</body></html>
"""
open(os.path.join(ROOT, "index.html"), "w", encoding="utf-8").write(page)
print("wrote", os.path.join(ROOT, "index.html"), len(items), "sounds,", sonniss, "recordings")
