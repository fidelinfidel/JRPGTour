"""Builds the world map (map 1): the dragon emote (tools/maps/world/dragon_emote.png) as an island.

    python tools/maps/build_world.py             the recoloured tiles, their tileset, the map and its picture
    python tools/maps/build_world.py --picture   only the picture the World Map screen shows, from the map as it is now

Run the second one after changing the map in Godot's tile editor. The first one never writes over a map that has been
edited since (delete scenes/maps/Map001.tscn and data/maps/Map001.json first to start again).
The green parts are grass, the purple spikes purple woods, the black lines black woods, the eyes salt flats with a black
pupil, and the tongue red fields. Landmark places are at the top of build().
The map has been changed since: tools/maps/edit_world.gd (which also redraws the picture, without Python).
"""
import argparse
import base64
import colorsys
import heapq
import json
import math
import os
import random
import re
import struct
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
sys.path[:0] = [HERE, os.path.join(HERE, "..")]
from mapkit import Room, cmd  # noqa: E402
from add_terrains import FLOOR_TABLE, CORNERS, SIDES, connections, peering_bits  # noqa: E402

S, PAD_X, PAD_Y, W, H = 1.35, 6, 9, 93, 97       # tiles per emote pixel, sea round it, the map's size
NEW = 20                                         # the recoloured sheet's source id
TILESET = "resources/tilesets/area_world.tres"
SHEET = "assets/tilesets/areas/world_dragon.png"
PICTURE = "assets/graphics/Pictures/WorldMap.png"
PICTURE_TILE = 4                                 # pixels per tile in the picture

SHAPE = {frozenset(d for d, on in connections(FLOOR_TABLE, s).items() if on): s for s in range(47)}


def path(p):
    return os.path.join(ROOT, p)


# ---------------------------------------------------------------- tiles

def tint(hue, sat=1.0, val=1.0, only=None):
    """Recolours a tile. only: which pixels, by (hue, saturation)."""
    def f(p):
        h, s, v = colorsys.rgb_to_hsv(*(c / 255 for c in p[:3]))
        if only and not only(h * 360, s):
            return p
        r, g, b = colorsys.hsv_to_rgb(hue / 360, min(1, s * sat), min(1, v * val))
        return round(r * 255), round(g * 255), round(b * 255), p[3]
    return f


GRASSY = lambda h, s: 62 < h < 170                # noqa: E731  leaves the sand round a grass tile alone
# name: (row on World_A2 to start from, recolour)
RECOLOURED = [
    ("purple ground", 2, tint(278, 0.95, 0.95, GRASSY)),
    ("pink ground", 2, tint(330, 1.05, 1.15, GRASSY)),
    ("red ground", 2, tint(4, 1.1, 1.35, GRASSY)),
    ("purple woods", 4, tint(282, 1.0, 1.0)),
    ("black woods", 5, tint(230, 0.35, 0.42)),
    ("black ground", 18, tint(240, 0.5, 0.32)),
    ("green mountains", 15, tint(105, 1.1, 0.8)),
    ("purple mountains", 15, tint(280, 1.2, 0.95)),
    ("pink mountains", 15, tint(332, 1.3, 1.1)),
]
SEA, DEEP = (0, 0), (0, 1)
GRASS, DARK, WOODS, HILLS, SALT, ROAD = (1, 2), (1, 1), (1, 4), (1, 6), (1, 24), (1, 13)
N = {name: (NEW, i) for i, (name, _, _) in enumerate(RECOLOURED)}


def make_tileset():
    src = Image.open(path("assets/tilesets/baked/World_A2.png")).convert("RGBA")
    sheet = Image.new("RGBA", (47 * 32, 32 * len(RECOLOURED)))
    text = open(path("resources/tilesets/tileset_01.tres"), encoding="utf-8").read()
    a2 = text[text.index('id="src_1"]'):text.index('id="src_5"]')]
    flags = {(int(x), int(y)): int(f) for x, y, f in re.findall(r"(\d+):(\d+)/0/custom_data_0 = (\d+)", a2)}
    first = 1 + max(int(n) for n in re.findall(r"terrain_set_0/terrain_(\d+)/name", text))
    lines, terrains = [], []
    for i, (name, row, recolour) in enumerate(RECOLOURED):
        t = src.crop((0, row * 32, 47 * 32, row * 32 + 32))
        t.putdata([recolour(p) for p in t.getdata()])
        sheet.paste(t, (0, i * 32))
        r, g, b, _ = t.resize((1, 1)).getpixel((0, 0))
        terrains += [f'terrain_set_0/terrain_{first + i}/name = "Dragon: {name}"',
                     f"terrain_set_0/terrain_{first + i}/color = Color({r / 255:.3f}, {g / 255:.3f}, {b / 255:.3f}, 1)"]
        for s in range(47):
            lines += [f"{s}:{i}/0 = 0", f"{s}:{i}/0/terrain_set = 0", f"{s}:{i}/0/terrain = {first + i}"]
            lines += [f"{s}:{i}/0/terrains_peering_bit/{b} = {first + i}" for b in peering_bits(FLOOR_TABLE, s)]
            lines += [f"{s}:{i}/0/custom_data_0 = {flags[s, row]}"]
    sheet.save(path(SHEET))
    text = text.replace("[sub_resource", f'[ext_resource type="Texture2D" path="res://{SHEET}" id="20"]\n\n[sub_resource', 1)
    text = text.replace("\n[resource]", f'\n[sub_resource type="TileSetAtlasSource" id="src_{NEW}"]\ntexture = ExtResource("20")\n'
                        "texture_region_size = Vector2i(32, 32)\n" + "\n".join(lines) + "\n\n[resource]", 1)
    text = text.replace("terrain_set_1/mode", "\n".join(terrains) + "\nterrain_set_1/mode", 1)
    text = text.rstrip("\n") + f'\nsources/{NEW} = SubResource("src_{NEW}")\n'
    text = re.sub(r"load_steps=(\d+)", lambda m: f"load_steps={int(m[1]) + 2}", text, count=1)
    open(path(TILESET), "w", encoding="utf-8", newline="\n").write(text)


# ---------------------------------------------------------------- the dragon

def trace():
    """The emote as letters, one per tile: G and g light and dark green, p purple, k pink, r red, w white, # black."""
    im = Image.open(os.path.join(HERE, "world", "dragon_emote.png")).convert("RGBA").resize((560, 560), Image.LANCZOS)
    g = {}
    for ty in range(H):
        for tx in range(W):
            x, y = (tx + .5) / S - PAD_X, (ty + .5) / S - PAD_Y
            if not (0 <= x < 56 and 0 <= y < 56):
                continue
            px = [im.getpixel((min(559, max(0, int((x + dx) * 10))), min(559, max(0, int((y + dy) * 10)))))
                  for dx in (-.3, 0, .3) for dy in (-.3, 0, .3)]
            r, gr, b, a = (sum(p[i] for p in px) / 9 for i in range(4))
            h, s, v = colorsys.rgb_to_hsv(r / 255, gr / 255, b / 255)
            h *= 360
            if a >= 128:
                g[tx, ty] = ("#" if v < .27 else "w" if s < .25 and v > .6 else "p" if 255 < h < 305 else "k" if 305 <= h < 348
                             else "r" if h >= 348 or h < 25 else "G" if v > .55 else "g")
    # The picture is cut off at its edges: leave the wing out, and finish the spikes, the horn and the neck.
    for (x, y) in list(g):
        if (x >= 70 and 26 <= y <= 32) or (x > 76 and 33 <= y <= 57) or (y >= 57 and x > 63 + (y - 57) * .78):
            del g[x, y]
    for x0, x1, step, rows, c in ((49, 60, 1.0, 6, "p"), (75, 80, 1.1, 4, "p"), (22, 26, 0.3, 3, "k")):
        for d in range(1, rows + 1):
            half = (x1 - x0) / 2 * (1 - d / (rows + 1))
            mid = (x0 + x1) / 2 + step * d
            for x in range(round(mid - half), round(mid + half) + 1):
                g[x, 12 - d] = c
        for x in range(x0, x1 + 1):
            g[x, 12] = c
    last = {x: g[x, 87] for x in range(W) if (x, 87) in g and x >= 32}
    for d in range(1, 6):
        for x, c in last.items():
            if 33 + d ** 1.7 <= x <= 84 - d ** 1.9:
                g[x, 87 + d] = c
    # Colours the blur between two areas made up: only the eyes and the tooth are white, and only the tongue is red.
    for (x, y), c in list(g.items()):
        if math.hypot(x - 24.5, y - 40.5) < 8 or math.hypot(x - 51.5, y - 50.5) < 9.6 or (43 <= x <= 47 and 73 <= y <= 78 and c in "wp"):
            g[x, y] = "#" if c == "#" else "w"
        elif c == "p" and y >= 40 or c == "r" and x > 36:
            g[x, y] = "k"
        if 47 <= y <= 57 and x > 72 - (y - 47) * .9 and c in "gG#":
            del g[x, y]
    left = {c for c in g if g[c] == "w" or g[c] == "r" and c[1] < 60}
    while left:                                        # slivers of white outside the eyes
        todo = [left.pop()]
        part = set(todo)
        while todo:
            x, y = todo.pop()
            for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if n in left:
                    left.remove(n); part.add(n); todo.append(n)
        for c in part:
            g[c] = "r" if c[1] > 78 else "w" if len(part) > 8 else "G"
    # Black round the outside becomes deep water, up to three tiles in.
    sea = {(x, y) for x in range(W) for y in range(H) if (x, y) not in g}
    rim, deep = sea, set()
    for _ in range(3):
        rim = {n for x, y in rim for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)) if g.get(n) == "#"} - deep
        deep |= rim
    for c in deep:
        del g[c]
    # Specks: a tile unlike all four neighbours takes after them. Then drop bits of land that float off on their own.
    for _ in range(2):
        for (x, y), c in list(g.items()):
            near = [g.get(n) for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))]
            if c not in near and any(near):
                g[x, y] = max((n for n in near if n), key=near.count)
    left, parts = set(g), []
    while left:
        todo = [left.pop()]
        part = set(todo)
        while todo:
            x, y = todo.pop()
            for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if n in left:
                    left.remove(n); part.add(n); todo.append(n)
        parts.append(part)
    for part in parts:
        if len(part) < 40:
            for c in part:
                del g[c]
    return g


# ---------------------------------------------------------------- the map

class World:
    id, title, scenes, w, h = 1, "JRPGWorld", "world_map", W, H
    event = Room.event

    def __init__(self):
        self.events = []
        self.kinds = {"Ground": {}, "Ground2": {}}   # cell: (source, row) of an autotile
        self.tiles = {}                              # Upper: single tiles
        self.flags = None

    def put(self, x, y, ax, ay, w=1, h=1):
        """A picture from World_B with its bottom left corner at x, y."""
        for i in range(w):
            for j in range(h):
                self.tiles[x + i, y - h + 1 + j] = (5, ax + i, ay + j)

    def layers(self):
        out = {}
        for name, kinds in self.kinds.items():
            out[name] = {}
            for (x, y), k in kinds.items():
                on = lambda dx, dy: kinds.get((x + dx, y + dy), k if not (0 <= x + dx < W and 0 <= y + dy < H) else None) == k  # noqa: E731,B023
                sides = {d for d in SIDES.values() if on(*d)}
                corners = {(dx, dy) for dx, dy in CORNERS.values() if (dx, 0) in sides and (0, dy) in sides and on(dx, dy)}
                out[name][x, y] = (k[0], SHAPE[frozenset(sides | corners)], k[1])
        out["Shadows"], out["Upper"] = {}, self.tiles
        return out

    def passable(self, x, y):
        layers = self._layers = getattr(self, "_layers", None) or self.layers()
        for name in ("Upper", "Ground2", "Ground"):
            c = layers[name].get((x, y))
            if c and not self.flags.get(c, 0) & 0x10:
                return not self.flags.get(c, 0) & 0x0F
        return False

    def reach(self, start, solid=()):
        self._layers = None
        seen, todo = {start}, [start]
        while todo:
            x, y = todo.pop()
            for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if n not in seen and n not in solid and self.passable(*n):
                    seen.add(n); todo.append(n)
        return seen


def tile_flags():
    text, flags = open(path(TILESET), encoding="utf-8").read(), {}
    for sid, body in re.findall(r'id="src_(\d+)"\]\n(.*?)(?=\n\[)', text, re.S):
        for x, y, f in re.findall(r"(\d+):(\d+)/0/custom_data_0 = (\d+)", body):
            flags[int(sid), int(x), int(y)] = int(f)
    return flags


def build():
    town, woods, onett, cave, city = (64, 82), (66, 25), (35, 58), (27, 81), (14, 65)   # each landmark's left tile, bottom row
    rocks = None
    g, m, rng = trace(), World(), random.Random(204)
    ground, over = m.kinds["Ground"], m.kinds["Ground2"]
    pupils = ((20.5, 38, 4.6), (57.5, 50, 5.6))
    for x in range(W):
        for y in range(H):
            c = g.get((x, y))
            pupil = any(math.hypot(x - a, y - b) <= r for a, b, r in pupils)
            ground[x, y] = SEA if c is None else (N["black ground"] if c == "#" and pupil else SALT if c == "w" else N["purple ground"] if c == "p"
                            else N["pink ground"] if c == "k" else N["red ground"] if c == "r" else GRASS)
            if c is None and any((x + i, y + j) in g for i in range(-2, 3) for j in range(-2, 3)):
                pass
            elif c is None:
                over[x, y] = DEEP
            elif c == "#" and not pupil:
                over[x, y] = N["black woods"]
            elif c == "g":
                over[x, y] = DARK
    land = set(g)

    def coast(c, n=1):
        return any((c[0] + i, c[1] + j) not in land for i in range(-n, n + 1) for j in range(-n, n + 1))

    # Clumps of woods, hills and mountains, kept off the coast and away from the landmarks.
    marks = [town, woods, onett, cave, city]
    def clump(kind, on, count, size, away=5):
        spots = sorted(c for c in g if g[c] in on and c not in over or g.get(c) in on and over.get(c) == DARK)
        for _ in range(count):
            cx, cy = rng.choice(spots)
            r = rng.uniform(*size)
            for c in spots:
                if (math.hypot(c[0] - cx, (c[1] - cy) * 1.3) + rng.uniform(-.5, .5) <= r and not coast(c)
                        and all(math.hypot(c[0] - a - .5, c[1] - b) > away for a, b in marks)):
                    over[c] = kind
    clump(N["purple mountains"], "p", 8, (1.2, 2.2))
    clump(N["purple woods"], "p", 16, (1.5, 3.4), 2)
    clump(N["pink mountains"], "k", 9, (1.2, 2.4))
    clump(WOODS, "g", 20, (1.2, 2.4), 3)
    clump(WOODS, "G", 14, (1.0, 1.8), 4)
    clump(HILLS, "G", 12, (1.0, 1.6), 4)

    # A ridge along the shaded side of the snout walls the big city off: the only way in is the road, which is blocked.
    strip = set()
    for y in range(51, 77):
        row = min(x for x, y2 in land if y2 == y)
        strip |= {(x, y) for x in range(row, row + 7) if (x, y) in land}
    ridge = {(x, y) for x, y in land - strip if any((x + i, y + j) in strip for i in (-1, 0, 1) for j in (-1, 0, 1))}
    ridge |= {(x, y) for x, y in land - strip if (x - 1, y) in ridge}
    m.flags = tile_flags()
    for c in ridge:
        over[c] = N["green mountains"]
    gate_y = 63
    gate = sorted(x for x, y in ridge if y == gate_y)
    for x in gate:
        over.pop((x, gate_y))
        ridge.discard((x, gate_y))
    rocks = (gate[0], gate_y)

    # Roads between the landmarks, cheapest over open ground.
    def road(a, b):
        cost = lambda c: 99 if c in ridge or c not in land else 3 if ground[c] in (SALT, N["black ground"]) else (  # noqa: E731
            .35 if over.get(c) == ROAD else 6 if coast(c) else 9 if over.get(c) in (N["black woods"], N["purple mountains"], N["pink mountains"], HILLS) else 3 if over.get(c) not in (None, DARK) else 1)
        noise = {c: rng.uniform(0, .9) for c in sorted(land)}
        best, todo, prev = {a: 0}, [(0, a)], {}
        while todo:
            d, c = heapq.heappop(todo)
            if c == b:
                break
            for n in ((c[0] + 1, c[1]), (c[0] - 1, c[1]), (c[0], c[1] + 1), (c[0], c[1] - 1)):
                if n not in land or n in blocked:
                    continue
                e = d + cost(n) + noise[n]
                if e < best.get(n, 1e9):
                    best[n], prev[n] = e, c
                    heapq.heappush(todo, (e, n))
        while b != a:
            over[b] = ROAD
            b = prev[b]
        over[a] = ROAD
    blocked = {(x + i, y - j) for x, y, w, h in ((*town, 2, 1), (*woods, 2, 2), (*onett, 2, 1), (*cave, 1, 1), (*city, 2, 2)) for i in range(w) for j in range(h)}
    for c in blocked:
        ground[c] = ground[c] if c in land else GRASS
        over.pop(c, None)
    front = {n: (x, y + 1) for n, (x, y) in (("town", town), ("woods", woods), ("onett", onett), ("cave", cave), ("city", city))}
    road(front["town"], front["woods"])
    road(front["town"], front["onett"])
    road(front["onett"], front["cave"])
    road(front["onett"], front["city"])

    m.put(*town, 2, 8, 2)            # a village and its fields
    m.put(*woods, 3, 1); m.put(woods[0] + 1, woods[1], 3, 1)
    m.put(*onett, 0, 7, 2)           # red and blue roofs
    m.put(*cave, 1, 2)
    m.put(*city, 0, 11, 2, 2)        # the walled city
    for name, (x, y), w in (("JRPGTown", town, 2), ("LostWoods", woods, 2), ("Onett", onett, 2), ("PersonaCave", cave, 1), ("BigCity", city, 2)):
        for i in range(w):
            m.event(f"{name}{i + 1}", x + i, y, touch=True, solid=False)
    m.event("CityRocks", *rocks, gone=FLAGS["Dungeon1Cleared"], fixed=True)
    m.events[-1]["pages"][0]["graphic"]["tile_id"] = 1 * 8 + 5   # the heap of rocks on World_B

    everywhere = m.reach(front["town"])
    shut = m.reach(front["town"], {rocks})
    for n, c in front.items():
        assert c in everywhere, f"{n} can't be reached"
        assert (c in shut) == (n != "city"), f"{n} with the rocks there: {c in shut}"
    print(f"{len(land)} tiles of land, {len(everywhere)} reachable, {len(everywhere) - len(shut)} of them behind the rocks at {rocks}")
    print("in front of each landmark:", front)
    return m


FLAGS = {"Dungeon1Cleared": 14}


def packed(cells):
    data = struct.pack("<H", 0) + b"".join(struct.pack("<hhHHHH", x, y, s, ax, ay, 0) for (x, y), (s, ax, ay) in sorted(cells.items(), key=lambda c: (c[0][1], c[0][0])))
    return base64.b64encode(data).decode()


def write_map(m):
    text = ('[gd_scene load_steps=3 format=3]\n\n[ext_resource type="Script" path="res://scripts/map/GameMap.cs" id="1"]\n'
            f'[ext_resource type="TileSet" path="res://{TILESET}" id="2"]\n\n[node name="Map001" type="Node2D"]\nscript = ExtResource("1")\nMapId = 1\n\n')
    for name, cells in m.layers().items():
        data = f'tile_map_data = PackedByteArray("{packed(cells)}")\n' if cells else ""
        text += f'[node name="{name}" type="TileMapLayer" parent="."]\n{data}tile_set = ExtResource("2")\n\n'
    text += '[node name="Characters" type="Node2D" parent="."]\ny_sort_enabled = true\n'
    m.regions = {}
    data = Room.data(m, [], 0)
    data["name"] = "JRPG World"
    data["party_follows"] = True
    from build_tiles import write
    write("scenes/maps/Map001.tscn", text)
    write("data/maps/Map001.json", json.dumps(data, indent=1))


# ---------------------------------------------------------------- the picture

def picture(scale):
    scene = open(path("scenes/maps/Map001.tscn"), encoding="utf-8").read()
    text = open(path(TILESET), encoding="utf-8").read()
    ext = {i: p for p, i in re.findall(r'type="Texture2D"[^\n]*?path="res://([^"]+)"[^\n]*? id="([^"]+)"', text)}
    ids = {b: int(a) for a, b in re.findall(r'sources/(\d+) = SubResource\("([^"]+)"\)', text)}
    sheets = {ids[s]: Image.open(path(ext[t])).convert("RGBA") for s, t in
              re.findall(r'\[sub_resource type="TileSetAtlasSource" id="([^"]+)"\]\ntexture = ExtResource\("([^"]+)"\)', text)}
    im = Image.new("RGBA", (W * 32, H * 32))
    for name in ("Ground", "Ground2", "Upper"):
        body = scene[scene.index(f'[node name="{name}"'):]
        body = body[:body.index("tile_set = ")]
        got = re.search(r'PackedByteArray\("([^"]*)"\)', body)
        raw = base64.b64decode(got[1]) if got else b""
        for i in range(2, len(raw), 12):
            x, y, s, ax, ay, _ = struct.unpack("<hhHHHH", raw[i:i + 12])
            im.alpha_composite(sheets[s].crop((ax * 32, ay * 32, ax * 32 + 32, ay * 32 + 32)), (x * 32, y * 32))
    return im.resize((W * scale, H * scale), Image.BOX).convert("RGB")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--picture", action="store_true", help="only redraw the World Map screen's picture")
    ap.add_argument("--preview", help="also save a bigger picture here")
    a = ap.parse_args()
    if not a.picture:
        make_tileset()
        write_map(build())
    picture(PICTURE_TILE).save(path(PICTURE))
    if a.preview:
        picture(10).save(a.preview)


if __name__ == "__main__":
    main()
