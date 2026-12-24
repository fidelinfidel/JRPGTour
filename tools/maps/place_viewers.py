"""Puts the viewers who picked the tour's games into the towns and the homes, and Onett's doors on the buildings that open.

    python tools/maps/place_viewers.py

Who stands where and what they look like is in viewers.csv: edit it (in any spreadsheet) and run this again. A viewer of
the tour list who isn't in it yet is given a free spot and look, and added to it.
- maps: only events called "Viewer <name>" and the doors in DOORS are touched. The rest of each map stays as it is.
- dialogue/viewers.dialogue: gets a scene with placeholders for each viewer who has none. Scenes that are there are
  never changed, so the lines written in them are safe.
The big city's maps then count as edited, so build_city.py leaves them alone.
"""
import collections
import csv
import json
import os
import random
import re

from mapkit import Room, cmd
from maptiles import Map, path

CSV = path("tools/maps/viewers.csv")
FIELDS = ["viewer", "map", "x", "y", "facing", "sheet", "index"]
SCENES = path("dialogue/viewers.dialogue")
# Already someone in the game (with scenes of their own), or nobody in particular.
ELSEWHERE = {"deformedfactotum", "nakuri", "fidelinfidel", "manadryad", "axelrod", "mizawaltz", "misterjrpg", "kolthorthebarbarian", "jrpgtourcommunity"}
DOOR = ("!Door1", 4)
# Onett's doors: event name, tile, scene. The first two were there before; they only get their door.
DOORS = [("Drugstore", 21, 9, None), ("Inn", 26, 9, None)] + [(f"Door{n}", x, y, f"homes ~ OnettHome{n}_Door") for n, x, y in
         (("West", 5, 22), ("Brown", 2, 26), ("Stone", 48, 27), ("East", 52, 26), ("Pink", 33, 53), ("Yellow", 55, 51))]
# Where newcomers go, in tour order: (map, how many, a tile the player gets to)
ONETT = [(14, 23, (31, 1)), (34, 4, (10, 11)), (35, 3, (9, 11)), (36, 4, (10, 12)), (37, 3, (9, 11)), (38, 4, (10, 12)), (39, 3, (9, 11))]
CITY = [(21, 3, (16, 24)), (22, 6, (27, 32)), (40, 3, (8, 11)), (41, 4, (9, 11)), (25, 5, (21, 36)), (42, 3, (8, 11)), (43, 4, (9, 11)),
        (28, 4, (42, 16)), (44, 3, (8, 10)), (27, 1, (17, 26)), (32, 2, (4, 23)), (45, 9, (9, 11))]
KIDS = {("People1", 0), ("People1", 1), ("People5", 0), ("People5", 1), ("People6", 0), ("People6", 4), ("People7", 0), ("People7", 4)}
LOOKS = [(s, i) for s in ("Actor1", "Actor2", "Actor3", *(f"People{n}" for n in range(1, 9))) for i in range(8)
         if (s, i) not in KIDS | {("People3", 7), ("People8", 5), ("People8", 7)}] + [("Actor4", i) for i in range(8)] + [("Actor5", i) for i in (0, 1, 2, 3, 4, 5, 7)]


def key(name):
    return re.sub(r"[^a-z0-9]", "", name.replace("(community decides)", "").lower())


def viewers():
    """{key: (name, [game, ...])} in tour order; the name is spelt the way the sheet has it most."""
    names, games = collections.defaultdict(collections.Counter), collections.defaultdict(list)
    for part in open(path("data/database/tour_list.tres"), encoding="utf-8").read().split("[sub_resource")[1:]:
        f = dict(re.findall(r'^(\w+) = "?(.*?)"?$', part, re.M))
        if "Number" not in f or not f.get("PickedBy"):
            continue
        k = key(f["PickedBy"])
        names[k][f["PickedBy"].replace("(community decides)", "").strip()] += 1
        games[k].append((int(f["Number"]), f["Name"].replace('\\"', '"'), f.get("Rating", "0"), f.get("Verdict", "").replace('\\"', '"')))
    return {k: (names[k].most_common(1)[0][0], sorted(games[k])) for k in sorted(games, key=lambda k: min(games[k])) if k not in ELSEWHERE}


def spots(map_id, start, count, taken, rng):
    """Free tiles where nobody blocks anything: every tile that could be reached still can."""
    m = Map(map_id)
    big = m.w > 25
    solid = m.solid() | taken
    before = m.reach(start, solid)
    things = [(e["x"], e["y"]) for e in m.events if e and not e["name"].startswith("Viewer ")]
    walks = [(e["x"], e["y"]) for e in m.events if e and any(p["move_type"] for p in e["pages"])]
    touch = [(e["x"], e["y"]) for e in m.events if e and any(p["trigger"] == 1 for p in e["pages"])]
    far = lambda c, others, n: all(max(abs(c[0] - x), abs(c[1] - y)) >= n for x, y in others)
    ring = [(i, j) for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j]
    free = [c for c in sorted(before) if c not in taken
            and not m.layers["Upper"].get(c) and not m.layers["Upper"].get((c[0], c[1] - 1))    # nothing in front of them
            and far(c, things, 2) and far(c, touch, 3) and far(c, [start], 3 if big else 2)
            and not any(abs(c[1] - y) <= 4 and abs(c[0] - x) <= 12 for x, y in walks)
            and (not big or all((c[0] + i, c[1] + j) in before for i, j in ring) and m.layers["Ground"][c][0] != 4 or not big)]
    out = []
    for gap in ((7, 6, 5, 4, 3) if big else (4, 3, 2)):
        rng.shuffle(free)
        for c in free:
            if len(out) < count and far(c, out + sorted(taken), gap) and m.reach(start, solid | set(out) | {c}) >= before - set(out) - {c}:
                out.append(c)
    assert len(out) == count, f"map {map_id}: room for {len(out)} of {count}"
    return out


def table(people):
    rows = list(csv.DictReader(open(CSV, encoding="utf-8"))) if os.path.exists(CSV) else []
    have = {key(r["viewer"]) for r in rows}
    new = [k for k in people if k not in have]
    if new:
        rng = random.Random(204)
        looks = [l for l in LOOKS if l not in {(r["sheet"], int(r["index"])) for r in rows}]
        if not rows:
            assert len(new) <= sum(n for _, n, _ in ONETT + CITY)
        cut, places = sum(n for _, n, _ in ONETT), []
        for group, who in ((ONETT, new[:cut]), (CITY, new[cut:])):
            left, slots = len(who), []
            for map_id, n, start in group:
                n = min(n, left)
                left -= n
                taken = {(int(r["x"]), int(r["y"])) for r in rows if int(r["map"]) == map_id}
                slots += [(map_id, *c) for c in spots(map_id, start, n, taken, rng)] if n else []
            if group is ONETT: rng.shuffle(slots)       # the city's stay in story order: its last streets open last
            places += list(zip(who, slots))
        city, town = [l for l in looks if not l[0] in ("Actor4", "Actor5")], looks
        rng.shuffle(town); rng.shuffle(city)            # the city's townsfolk already wear Actor4 and Actor5
        for k, (map_id, x, y) in reversed(places):
            look = next(l for l in (city if map_id >= 21 and map_id not in range(34, 40) else town[::-1]) if l in looks)
            if k == "nightbot": look = ("People4", 6)
            elif look == ("People4", 6): look = next(l for l in city if l in looks and l != look)
            if look in looks: looks.remove(look)
            rows.append(dict(viewer=people[k][0], map=map_id, x=x, y=y, facing=rng.choice((2, 2, 2, 4, 6)), sheet=look[0], index=look[1]))
        order = list(people)
        rows.sort(key=lambda r: order.index(key(r["viewer"])))
        with open(CSV, "w", encoding="utf-8", newline="") as f:
            w = csv.DictWriter(f, FIELDS)
            w.writeheader()
            w.writerows(rows)
    return rows


def event(name, x, y, scene, facing=2, sprite=("", 0), door=False):
    class Plain: pass
    r = Plain()
    r.scenes, r.title, r.events = "", "", []
    Room.event(r, name, x, y, touch=door, sprite=sprite, facing=facing)
    e = r.events[0]
    e["pages"][0]["list"] = [cmd(108, [f"scene: {scene}"]), cmd(0, [])]
    if door: e["pages"][0]["graphic"]["pattern"], e["pages"][0]["walk_anime"] = 0, False
    return e


def write_maps(rows):
    by_map = collections.defaultdict(list)
    for r in rows:
        by_map[int(r["map"])].append(event("Viewer " + r["viewer"], int(r["x"]), int(r["y"]), "viewers ~ " + title(r["viewer"]), int(r["facing"]), (r["sheet"], int(r["index"]))))
    for f in os.listdir(path("data/maps")):
        map_id = int(f[3:6])
        file = path(f"data/maps/{f}")
        text = open(file, encoding="utf-8").read()
        data = json.loads(text)
        ids = {e["name"]: e["id"] for e in data["events"] if e}
        news = by_map[map_id]
        if map_id == 14:
            for name, x, y, scene in DOORS:
                if scene: news.append(event(name, x, y, scene, sprite=DOOR, door=True)); continue
                p = next(e for e in data["events"] if e and e["name"] == name)["pages"][0]
                p["graphic"].update(character_name=DOOR[0], character_index=DOOR[1], direction=2, pattern=0)
                p["walk_anime"] = False
        mine = {n["name"] for n in news}
        data["events"] = [e for e in data["events"] if not e or e["name"] not in mine and not e["name"].startswith("Viewer ")]
        top = max([e["id"] for e in data["events"] if e] + list(ids.values()) + [0])
        for n in news:      # a viewer keeps their number, which saves know them by
            if n["name"] not in ids: top += 1
            n["id"] = ids.get(n["name"], top)
        data["events"] = sorted(data["events"] + news, key=lambda e: e["id"] if e else 0)
        out = json.dumps(data, indent=1, ensure_ascii="\\u" in text or text.isascii())
        if json.loads(text) != data:
            open(file, "w", encoding="utf-8", newline="\n").write(out)


def title(name):
    t = re.sub(r"\W", "_", name)
    return t if not t[0].isdigit() else "_" + t


HEAD = """# The viewers who picked the tour's games, in tour order: one scene each. Where they stand and what they look like is in
# tools/maps/viewers.csv. A viewer becomes a follower once a game they picked is in the Dex and Cracen talks to them;
# those with more picks can be visited again after each new one.
# Lines starting "(Placeholder" show in game until you replace them: every line is yours to write.
# NewPick("name") is the game they are excited about, FollowersGained() what they just brought.
"""


def write_scenes(people, rows):
    text = open(SCENES, encoding="utf-8").read() if os.path.exists(SCENES) else HEAD
    for r in rows:
        k = key(r["viewer"])
        name, games = r["viewer"], people[k][1]
        if re.search(rf"^~ {re.escape(title(name))}$", text, re.M):
            continue
        s = f"\n~ {title(name)}\n"
        for n, g, rating, verdict in games:
            s += f"# Picked #{n} {g}" + (f", rated {rating}" if float(rating) else ", not rated yet") + (f': "{verdict}"' if verdict else "") + "\n"
        n = f'"{name}"'
        new = [f"\t# Placeholder (you write this): {name}, thrilled that you've beaten a game they picked.",
               f"\t{name}: (Placeholder: hey, I picked that game!\\n{{{{NewPick({n})}}}})"]
        if len(games) > 1:
            new = [f"\tif Following({n})", f"\t\t# Placeholder (you write this): {name}, a follower already, about another of their picks.",
                   f"\t\t{name}: (Placeholder: that's another one of mine!\\n{{{{NewPick({n})}}}})", "\telse"] + ["\t" + l for l in new]
        s += "\n".join([f"if NewPicks({n}) > 0", *new, f"\tdo Follow({n})", '\tdo PlaySound("Item3", 80)',
                        f"\t(Placeholder) {name} is following you!\\nFollowers +{{{{FollowersGained()}}}}",
                        f"elif Following({n})", f"\t# Placeholder (you write this): {name}, already following, with nothing new to say about their picks.",
                        f"\t{name}: (Placeholder: already a follower.)", "else",
                        f"\t# Placeholder (you write this): {name}, before you've beaten any game they picked.",
                        f"\t{name}: (Placeholder: small talk, before you've\\nbeaten a game they picked.)", "=> END"]) + "\n"
        text += s
    open(SCENES, "w", encoding="utf-8", newline="\n").write(text)


def main():
    people = viewers()
    rows = table(people)
    unknown = [r["viewer"] for r in rows if key(r["viewer"]) not in people]
    assert not unknown, f"not on the tour list: {unknown}"
    write_scenes(people, rows)
    write_maps(rows)
    print(len(people), "viewers:", dict(sorted(collections.Counter(int(r["map"]) for r in rows).items())))


if __name__ == "__main__":
    main()
