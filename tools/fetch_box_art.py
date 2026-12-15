"""One-time tool: pull a front cover for every TourGame from SteamGridDB.

For each game in data/database/tour_list.tres it searches SteamGridDB by name, downloads
the top-rated portrait grid, shrinks it to a 150x200 PNG in assets/graphics/BoxArt/NNN.png
(NNN = tour number) and points that game's BoxArt at it. Games it can't find keep BoxArt
empty, so the Dex keeps drawing their title card.

API key: create one yourself at steamgriddb.com (Profile > Preferences > API) and either set
STEAMGRIDDB_API_KEY or save it alone in %USERPROFILE%\\.steamgriddb_key (outside the repo).

Fixing a bad or missing match: add the tour number to tools/box_art_overrides.json, e.g.
    {"44": "Fire Emblem: The Blazing Blade", "120": {"id": 12345}, "7": null}
a string is a better search term, {"id": N} is an exact SteamGridDB game id, and null means
"no cover, keep the title card". Then rerun with --only 44,120 (or --force to redo all).

Run from the project root:  python tools/fetch_box_art.py [--force] [--only 1,2,3]
Box art is fine for this private gift but must be removed before any public release.
"""
import argparse
import difflib
import io
import json
import os
import re
import sys
import time
import urllib.parse
from pathlib import Path

import requests
from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parent.parent
TRES = ROOT / "data" / "database" / "tour_list.tres"
OUT_DIR = ROOT / "assets" / "graphics" / "BoxArt"
OVERRIDES = ROOT / "tools" / "box_art_overrides.json"
REPORT = ROOT / "tools" / "box_art_report.txt"
API = "https://www.steamgriddb.com/api/v2"
SIZE = (150, 200)  # 3:4, same shape as the Dex cards (60x80, 144x192)
GOOD, OK = 0.85, 0.6  # name-similarity thresholds: >= GOOD silent, >= OK listed to check, below = unmatched


def api_key():
    key = os.environ.get("STEAMGRIDDB_API_KEY", "").strip()
    if not key:
        f = Path.home() / ".steamgriddb_key"
        if f.exists():
            key = f.read_text(encoding="utf-8").strip()
    if not key:
        sys.exit("No SteamGridDB API key: set STEAMGRIDDB_API_KEY or save it in %USERPROFILE%\\.steamgriddb_key")
    return key


def read_games(text):
    """[(sub_resource id, number, name)] in file order."""
    games = []
    for block in re.finditer(r'\[sub_resource type="Resource" id="([^"]+)"\]\n(.*?)(?=\n\[|\Z)', text, re.S):
        body = block.group(2)
        num = re.search(r"^Number = (\d+)$", body, re.M)
        name = re.search(r'^Name = "((?:[^"\\]|\\.)*)"$', body, re.M)
        if num and name:
            games.append((block.group(1), int(num.group(1)), name.group(1).replace('\\"', '"')))
    return games


def norm(s):
    s = s.lower().replace("é", "e").replace("&", "and")
    s = re.sub(r"\(.*?\)", "", s)
    return re.sub(r"[^a-z0-9]+", " ", s).strip()


def similarity(a, b):
    return difflib.SequenceMatcher(None, norm(a), norm(b)).ratio()


ROMAN = {"i": 1, "ii": 2, "iii": 3, "iv": 4, "v": 5, "vi": 6, "vii": 7, "viii": 8, "ix": 9, "x": 10,
         "xi": 11, "xii": 12, "xiii": 13, "xiv": 14, "xv": 15, "xvi": 16}


def sequel_numbers(s):
    """Numbers in a title (roman or arabic), so 'Valkyria Chronicles 4' never matches the first game."""
    out = set()
    for w in norm(s).split():
        if w.isdigit():
            out.add(int(w))
        elif w in ROMAN and w != "i":  # lone "I"/"X" are often words or letters; still count II-XVI and V
            out.add(ROMAN[w])
    out.discard(1)  # "Episode 1" vs "Episode I": a 1 never marks a sequel
    return out


class SGDB:
    def __init__(self, key):
        self.s = requests.Session()
        self.s.headers.update({"Authorization": f"Bearer {key}", "User-Agent": "box-art-fetch/1.0"})

    def get(self, path, **params):
        for attempt in range(4):
            r = self.s.get(f"{API}{path}", params=params, timeout=30)
            if r.status_code == 429:
                time.sleep(2 + attempt * 3)
                continue
            if r.status_code == 404:
                return []
            r.raise_for_status()
            time.sleep(0.25)
            return r.json().get("data") or []
        r.raise_for_status()

    def search(self, term):
        return self.get("/search/autocomplete/" + urllib.parse.quote(term, safe=""))

    def best_grid(self, game_id):
        for dims in ("600x900,342x482,660x930", None):  # portrait covers first, then anything
            params = {"types": "static", "nsfw": "false", "humor": "false", "mimes": "image/png,image/jpeg"}
            if dims:
                params["dimensions"] = dims
            grids = self.get(f"/grids/game/{game_id}", **params)
            if grids:
                return max(grids, key=lambda g: g.get("score", 0))
        return None


def save_cover(url, dest):
    r = requests.get(url, timeout=60, headers={"User-Agent": "box-art-fetch/1.0"})
    r.raise_for_status()
    img = Image.open(io.BytesIO(r.content)).convert("RGB")
    ImageOps.fit(img, SIZE, Image.LANCZOS, centering=(0.5, 0.5)).save(dest, optimize=True)


def patch_tres(text, numbers_with_art, games):
    """Rewrite BoxArt ext_resources/assignments so exactly the games with a PNG point at it."""
    text = re.sub(r'\[ext_resource type="Texture2D" path="res://assets/graphics/BoxArt/[^"]*" id="[^"]*"\]\n', "", text)
    text = re.sub(r'^BoxArt = ExtResource\("[^"]*"\)\n', "", text, flags=re.M)
    ids = {num: sub_id for sub_id, num, _ in games}
    lines = "".join(
        f'[ext_resource type="Texture2D" path="res://assets/graphics/BoxArt/{n:03d}.png" id="box_{n:03d}"]\n'
        for n in sorted(numbers_with_art))
    # new ext_resources go right after the last existing one
    last = list(re.finditer(r"^\[ext_resource [^\n]*\]\n", text, re.M))[-1]
    text = text[:last.end()] + lines + text[last.end():]
    for n in numbers_with_art:
        sub = ids[n]
        pat = re.compile(r'(\[sub_resource type="Resource" id="%s"\]\n.*?)(?=\n\n|\n\[|\Z)' % re.escape(sub), re.S)
        text = pat.sub(lambda m: m.group(1) + f'\nBoxArt = ExtResource("box_{n:03d}")', text, count=1)
    return text


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--force", action="store_true", help="re-download covers that already exist")
    ap.add_argument("--only", help="comma-separated tour numbers to (re)fetch")
    args = ap.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")

    text = TRES.read_text(encoding="utf-8")
    games = read_games(text)
    overrides = json.loads(OVERRIDES.read_text(encoding="utf-8")) if OVERRIDES.exists() else {}
    only = {int(x) for x in args.only.split(",")} if args.only else None
    OUT_DIR.mkdir(parents=True, exist_ok=True)

    sgdb = None
    unmatched, check, matched = [], [], []
    for _, num, name in games:
        dest = OUT_DIR / f"{num:03d}.png"
        key = str(num)
        if key in overrides and overrides[key] is None:
            if dest.exists():
                dest.unlink()
            unmatched.append((num, name, "override: no cover"))
            continue
        redo = args.force or (only is not None and num in only)
        if dest.exists() and not redo:
            continue
        if only is not None and num not in only:
            if not dest.exists():
                unmatched.append((num, name, "not fetched yet"))
            continue
        sgdb = sgdb or SGDB(api_key())
        dest.unlink(missing_ok=True)  # a refetch that fails must not leave the old (possibly wrong) cover
        ov = overrides.get(key)
        try:
            if isinstance(ov, dict) and "id" in ov:
                candidates = [({"id": ov["id"], "name": f"id {ov['id']}"}, 1.0)]
            else:
                term = ov if isinstance(ov, str) else re.sub(r"\s*\(.*?\)", "", name)
                results = sgdb.search(term)
                if not results:
                    unmatched.append((num, name, f"no search results for '{term}'"))
                    continue
                want = sequel_numbers(term)
                candidates = sorted(
                    ((g, 1.0 if isinstance(ov, str) else similarity(name, g["name"]))
                     for g in results[:10] if sequel_numbers(g["name"]) == want),
                    key=lambda c: -similarity(term, c[0]["name"]))
                candidates = [c for c in candidates if c[1] >= OK]
                if not candidates:
                    closest = max(results[:10], key=lambda g: similarity(term, g["name"]))["name"]
                    unmatched.append((num, name, f"closest was '{closest}'"))
                    continue
            grid = None
            for hit, score in candidates[:3]:  # next-best title if the best one has no covers
                grid = sgdb.best_grid(hit["id"])
                if grid:
                    break
            if not grid:
                unmatched.append((num, name, f"'{candidates[0][0]['name']}' has no covers"))
                continue
            save_cover(grid["url"], dest)
        except requests.RequestException as e:
            unmatched.append((num, name, f"error: {e}"))
            continue
        matched.append((num, name, hit["name"], score))
        if score < GOOD:
            check.append((num, name, hit["name"], score))
        print(f"{num:3d} {name} -> {hit['name']}")

    with_art = sorted(n for _, n, _ in games if (OUT_DIR / f"{n:03d}.png").exists())
    TRES.write_text(patch_tres(text, with_art, games), encoding="utf-8", newline="\n")

    out = [f"Covers: {len(with_art)}/{len(games)}", "", f"Unmatched (keep title card) - {len(unmatched)}:"]
    out += [f"  {n:3d}  {name}  [{why}]" for n, name, why in unmatched]
    out += ["", f"Loose name matches to eyeball - {len(check)}:"]
    out += [f"  {n:3d}  {name}  ->  {got}  ({s:.2f})" for n, name, got, s in check]
    REPORT.write_text("\n".join(out) + "\n", encoding="utf-8")
    print("\n".join(out))


if __name__ == "__main__":
    main()
