"""
Independent check for the migration: re-reads every message straight from the RPG Maker event data as it
was before its migration (the commits in BEFORE) and confirms tools/migration/expected_lines.json holds exactly
those messages, in order, with nothing added, dropped or changed. tests/scene_migration_test.tscn then
checks the .dialogue files against expected_lines.json.
"""
import json, os, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
# Each map as it was just before its migration.
BEFORE = {8: "243c9b1", 9: "243c9b1", 10: "243c9b1", 12: "243c9b1", 13: "243c9b1", 3: "243c9b1", 2: "243c9b1",
          5: "243c9b1", 6: "243c9b1", 11: "895478b", 14: "895478b"}
MAPS = list(BEFORE)

def messages(page):
    out, lst, i = [], page["list"], 0
    while i < len(lst):
        c = lst[i]
        i += 1
        if c["code"] != 101:
            continue
        lines = []
        while i < len(lst) and lst[i]["code"] == 401:
            lines.append(lst[i]["parameters"][0]); i += 1
        face, idx, bg, pos = c["parameters"]
        m = {"text": "\n".join(lines), "face": face, "face_index": idx, "background": bg, "position": pos}
        if i < len(lst) and lst[i]["code"] == 102:
            m["choices"], m["cancel"] = lst[i]["parameters"]
        out.append(m)
    return out

original = []
for m in MAPS:
    data = json.loads(subprocess.check_output(["git", "-C", ROOT, "show", f"{BEFORE[m]}:data/maps/Map{m:03}.json"]).decode("utf-8"))
    ev = data["events"]
    for e in sorted((x for x in (ev.values() if isinstance(ev, dict) else ev) if x), key=lambda x: x["id"]):
        for page in e["pages"]:
            original.extend(messages(page))
    # no other message commands hide anywhere else in the page (e.g. 102 without 101)
    for e in (x for x in (ev.values() if isinstance(ev, dict) else ev) if x):
        for page in e["pages"]:
            for c in page["list"]:
                if c["code"] == 102 and not any(o.get("choices") == c["parameters"][0] for o in original):
                    sys.exit(f"choices without a message on map {m}")

with open(os.path.join(ROOT, "tools/migration/expected_lines.json"), encoding="utf-8") as f:
    expected = [m for scene in json.load(f).values() for m in scene]

if original != expected:
    for k, (a, b) in enumerate(zip(original, expected)):
        if a != b:
            sys.exit(f"message {k} differs:\n original {a!r}\n expected {b!r}")
    sys.exit(f"count differs: {len(original)} original, {len(expected)} expected")
print(f"OK: all {len(original)} original messages are in expected_lines.json, unchanged and in order")
