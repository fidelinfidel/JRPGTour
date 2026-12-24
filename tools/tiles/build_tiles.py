"""Build the area tilesets: PNG sheets, Godot TileSets and a demo room each.

Usage (from the project root):
    python tools/tiles/build_tiles.py                 # every area
    python tools/tiles/build_tiles.py city sewer      # some areas
    python tools/tiles/build_tiles.py city --preview DIR   # also a 2x demo picture and a labelled catalogue

Per area it writes
    assets/tilesets/areas/<area>_terrain.png   autotiling ground, one row per terrain, 47 shapes across
    assets/tilesets/areas/<area>_objects.png   buildings, furniture, props, 16 tiles across; the later
                                               frames of moving ones (fire, water, smoke) follow to the right
    resources/tilesets/area_<area>.tres        TileSet with terrains, rm_flags (walkability) and draw order
    tests/tiles/demo_<area>.tscn               a small painted scene to look at in the editor

A PNG or .tres that was edited by hand is never overwritten (tools/sprites/guard.py). New objects are
always added at the end of the sheet, so maps painted with the earlier ones stay right: positions are
remembered in tools/tiles/layout/<area>.json.
"""
import argparse
import base64
import importlib
import json
import os
import struct
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path[:0] = [HERE, os.path.join(HERE, "areas"), os.path.join(ROOT, "tools"), os.path.join(ROOT, "tools", "sprites")]
import guard  # noqa: E402
import tilekit  # noqa: E402
from add_terrains import CORNERS, SIDES, connections  # noqa: E402
from convert_rmvxa import FLOOR_TABLE, SHADOW_SOURCE  # noqa: E402
from tilekit import T, edge_distance, rgb  # noqa: E402

AREAS = ["city", "sewer", "heist", "tower", "suburb", "island", "norse", "camp"]
COLS = 16
SHAPES = [connections(FLOOR_TABLE, s) for s in range(47)]
SHAPE_OF = {tuple(sorted(c.items())): i for i, c in enumerate(SHAPES)}
SOLID, OVER, WALK, COUNTER, LADDER = 0x0F, 0x10, 0x00, 0x8F, 0x20


class Area:
    def __init__(self, name, title):
        self.name, self.title = name, title
        self.terrains, self.objects = [], {}

    def terrain(self, name, tiles, cut=0, bands=(), bank=None, solid=False, radius=6, wob=0, post=None):
        """An autotile. tiles: a 1x1 Tile, or 4 of them for an animated one.
        bands: (distance, hex, alpha) edge stripes, outermost first. bank: (ramp, height), a wall face
        under the top edge, for pits and liquids. cut: pixels trimmed off, showing the ground below."""
        tiles = tiles if isinstance(tiles, list) else [tiles]
        self.terrains.append(dict(name=name, tiles=tiles, cut=cut, bands=bands, bank=bank,
                                  flag=SOLID if solid else WALK, radius=radius, wob=wob, post=post))

    def add(self, name, tile, solid=1, walk=False, flag=None):
        """solid: how many rows, from the bottom, block the way; rows above are drawn over characters.
        walk: the whole thing is floor."""
        self.objects[name] = dict(tile=tile, solid=solid, walk=walk, flag=flag)

    def cell_flag(self, o, row):
        if o["flag"] is not None:
            return o["flag"]
        if o["walk"]:
            return WALK
        return SOLID if row >= o["tile"].ch - o["solid"] else OVER

    # -- sheets --
    def terrain_shape(self, t, shape, frame):
        px = t["tiles"][frame % len(t["tiles"])].px.copy()
        conn = SHAPES[shape]
        d = edge_distance(conn, t["radius"], t["wob"], 11)
        cut = t["cut"]
        if t["bank"] is not None:
            rp, hgt = t["bank"]
            up = np.full((T, T), 99.0)
            Y = np.mgrid[0:T, 0:T][0] + .5
            if not conn[(0, -1)]:
                up = Y - cut
            m = up < hgt
            idx = np.clip(((.62 - .5 * up / hgt) * len(rp)).astype(int), 0, len(rp) - 1)
            px[m, :3] = rp[idx][m]
            m = (up >= hgt) & (up < hgt + 2)
            px[m, :3] *= .6
        for lim, col, a in reversed(list(t["bands"])):
            m = d < cut + lim
            px[m, :3] = px[m, :3] * (1 - a) + rgb(col) * a
        px[d < cut, 3] = 0
        return px

    def terrain_sheet(self):
        out = np.zeros((T * len(self.terrains), T * 48 * 4, 4))
        for r, t in enumerate(self.terrains):
            for f in range(len(t["tiles"])):
                for s in range(47):
                    x = (s + 48 * f) * T
                    out[r * T:(r + 1) * T, x:x + T] = self.terrain_shape(t, s, f)
        if all(len(t["tiles"]) == 1 for t in self.terrains):
            out = out[:, :T * 47]
        return img(out)

    def layout(self):
        path = os.path.join(HERE, "layout", self.name + ".json")
        old = json.load(open(path)) if os.path.exists(path) else {}
        used, pos = set(), {}

        def claim(n, x, y, o):
            pos[n] = [x, y, o["tile"].cw, o["tile"].ch]
            used.update((x + i, y + j) for i in range(o["tile"].cw) for j in range(o["tile"].ch))
        for n, o in self.objects.items():
            if n in old and old[n][2:] == [o["tile"].cw, o["tile"].ch]:
                claim(n, old[n][0], old[n][1], o)
        for n, (x, y, w, h) in old.items():     # never reuse a place a map may point at
            used.update((x + i, y + j) for i in range(w) for j in range(h))
        for n, o in self.objects.items():
            if n in pos:
                continue
            w, h, y = o["tile"].cw, o["tile"].ch, 0
            while n not in pos:
                for x in range(COLS - w + 1):
                    if all((x + i, y + j) not in used for i in range(w) for j in range(h)):
                        claim(n, x, y, o)
                        break
                y += 1
        os.makedirs(os.path.dirname(path), exist_ok=True)
        json.dump(pos, open(path, "w"), indent=0)
        return pos

    def moving_cells(self, n):
        """The cells (column, row) of an object that look different in some frame."""
        o = self.objects[n]
        px = [np.asarray(img(t.px)) for t in (o["tile"], *o.get("frames", []))]
        return {(i, j) for j in range(o["tile"].ch) for i in range(o["tile"].cw)
                if any((p[j * T:(j + 1) * T, i * T:(i + 1) * T] != px[0][j * T:(j + 1) * T, i * T:(i + 1) * T]).any() for p in px[1:])}

    def object_sheet(self, pos):
        """The still picture of everything, then the later frames of whatever moves, each a whole sheet further right."""
        rows = max(p[1] + p[3] for p in pos.values())
        moving = [n for n in pos if self.moving_cells(n)]
        out = np.zeros((rows * T, COLS * T * (tilekit.FRAMES if moving else 1), 4))
        for n, (x, y, w, h) in pos.items():
            o = self.objects[n]
            for f, t in enumerate([o["tile"]] + (o["frames"] if n in moving else [])):
                left = (x + COLS * f) * T
                out[y * T:(y + h) * T, left:left + w * T] = t.px
        return img(out)

    def tres(self, pos):
        L = ['[gd_resource type="TileSet" load_steps=7 format=3]', ""]
        paths = [f"areas/{self.name}_terrain.png", f"areas/{self.name}_objects.png", "shadow.png"]
        L += [f'[ext_resource type="Texture2D" path="res://assets/tilesets/{p}" id="{i}"]' for i, p in enumerate(paths, 1)]
        L += ["", '[sub_resource type="TileSetAtlasSource" id="src_0"]', f'resource_name = "{self.title} ground"',
              'texture = ExtResource("1")', "texture_region_size = Vector2i(32, 32)"]
        for r, t in enumerate(self.terrains):
            for s in range(47):
                k = f"{s}:{r}"
                n = len(t["tiles"])
                if n > 1:
                    L += [f"{k}/animation_separation = Vector2i(47, 0)", f"{k}/animation_frames_count = {n}"]
                    L += [f"{k}/animation_frame_{f}/duration = 0.4" for f in range(n)]
                L += [f"{k}/0 = 0", f"{k}/0/terrain_set = 0", f"{k}/0/terrain = {r}"]
                L += [f"{k}/0/terrains_peering_bit/{b} = {r}" for b, dd in {**SIDES, **CORNERS}.items() if SHAPES[s][dd]]
                L.append(f"{k}/0/custom_data_0 = {t['flag']}")
        L += ["", '[sub_resource type="TileSetAtlasSource" id="src_1"]', f'resource_name = "{self.title} objects"',
              'texture = ExtResource("2")', "texture_region_size = Vector2i(32, 32)"]
        for n, (x, y, w, h) in pos.items():
            o, moving = self.objects[n], self.moving_cells(n)
            for j in range(h):
                for i in range(w):
                    if not o["tile"].px[j * T:(j + 1) * T, i * T:(i + 1) * T, 3].any():
                        continue
                    fl = self.cell_flag(o, j)
                    if (i, j) in moving:
                        k = f"{x + i}:{y + j}"
                        L.append(f"{k}/animation_separation = Vector2i({COLS - 1}, 0)")
                        if len(moving) == 1:    # each one placed starts at its own moment; bigger things must stay in step
                            L.append(f"{k}/animation_mode = 1")
                        L.append(f"{k}/animation_frames_count = {tilekit.FRAMES}")
                        L += [f"{k}/animation_frame_{f}/duration = 0.18" for f in range(tilekit.FRAMES)]
                    L.append(f"{x + i}:{y + j}/0 = 0")
                    if fl & OVER:
                        L.append(f"{x + i}:{y + j}/0/z_index = 2")
                    L.append(f"{x + i}:{y + j}/0/custom_data_0 = {fl}")
        L += ["", f'[sub_resource type="TileSetAtlasSource" id="src_{SHADOW_SOURCE}"]', 'resource_name = "Shadows"',
              'texture = ExtResource("3")', "texture_region_size = Vector2i(32, 32)"]
        L += [f"{b}:0/0 = 0" for b in range(16)]
        L += ["", "[resource]", "tile_size = Vector2i(32, 32)", "terrain_set_0/mode = 0"]
        for r, t in enumerate(self.terrains):
            c = t["tiles"][0].px[..., :3].mean((0, 1)) / 255
            L += [f'terrain_set_0/terrain_{r}/name = "{t["name"]}"',
                  "terrain_set_0/terrain_%d/color = Color(%.3f, %.3f, %.3f, 1)" % ((r,) + tuple(np.clip(c * 1.4, 0, 1)))]
        L += ['custom_data_layer_0/name = "rm_flags"', "custom_data_layer_0/type = 2"]
        L += [f'sources/{i} = SubResource("src_{i}")' for i in (0, 1, SHADOW_SOURCE)]
        return "\n".join(L) + "\n"


class Demo:
    """A small painted room, written as a Godot scene and as a picture from the same cells."""

    def __init__(self, area, w, h):
        self.a, self.w, self.h = area, w, h
        self.layers = {"Ground": {}, "Ground2": {}, "Upper": {}}
        self.people = []

    def terrain(self, name, rects, layer="Ground"):
        r = [t["name"] for t in self.a.terrains].index(name)
        cells = {(x + i, y + j) for x, y, w, h in rects for i in range(w) for j in range(h)}

        def on(x, y):       # beyond the picture counts as more of the same
            return (min(max(x, 0), self.w - 1), min(max(y, 0), self.h - 1)) in cells
        for (x, y) in cells:
            c = {d: on(x + d[0], y + d[1]) for d in list(SIDES.values()) + list(CORNERS.values())}
            for (dx, dy) in CORNERS.values():
                c[(dx, dy)] = c[(dx, dy)] and c[(dx, 0)] and c[(0, dy)]
            self.layers[layer][(x, y)] = (0, SHAPE_OF[tuple(sorted(c.items()))], r)

    def fill(self, name, x, y, w, h, layer="Ground"):
        px, py, pw, ph = self.a.pos[name]
        for j in range(h):
            for i in range(w):
                self.layers[layer][(x + i, y + j)] = (1, px + i % pw, py + j % ph)

    def put(self, name, x, y, layer="Upper"):
        px, py, w, h = self.a.pos[name]
        t = self.a.objects[name]["tile"]
        for j in range(h):
            for i in range(w):
                if t.px[j * T:(j + 1) * T, i * T:(i + 1) * T, 3].any() and 0 <= x + i < self.w and 0 <= y + j < self.h:
                    self.layers[layer][(x + i, y + j)] = (1, px + i, py + j)

    def wall(self, name, x, y, w, layer="Ground2"):
        """A wall run w tiles wide: left end, repeated middle, right end."""
        px, py, _, h = self.a.pos[name]
        for i in range(w):
            c = 0 if i == 0 and x > 0 else 2 if i == w - 1 and x + w < self.w else 1
            for j in range(h):
                self.layers[layer][(x + i, y + j)] = (1, px + c, py + j)

    def person(self, sheet, x, y, row=0):
        self.people.append((sheet, x, y, row))

    def picture(self, terr, objs):
        out = Image.new("RGBA", (self.w * T, self.h * T), (8, 8, 12, 255))
        flags = {}
        for n, (x, y, w, h) in self.a.pos.items():
            for j in range(h):
                for i in range(w):
                    flags[(x + i, y + j)] = self.a.cell_flag(self.a.objects[n], j)
        for over in (False, True):
            for cells in self.layers.values():
                for (x, y), (src, ax, ay) in cells.items():
                    if (src == 1 and bool(flags[(ax, ay)] & OVER)) == over:
                        sh = terr if src == 0 else objs
                        out.alpha_composite(sh.crop((ax * T, ay * T, ax * T + T, ay * T + T)), (x * T, y * T))
            if not over:
                for sheet, x, y, row in self.people:
                    s = Image.open(os.path.join(ROOT, "assets/graphics/Characters", sheet + ".png")).convert("RGBA")
                    out.alpha_composite(s.crop((T, row * T, 2 * T, row * T + T)), (x * T, y * T - 4))
        return out

    def scene(self):
        L = [f"[gd_scene load_steps={2 + len(self.people)} format=3]", "",
             f'[ext_resource type="TileSet" path="res://resources/tilesets/area_{self.a.name}.tres" id="1"]']
        for i, p in enumerate(self.people):
            L.append(f'[ext_resource type="Texture2D" path="res://assets/graphics/Characters/{p[0]}.png" id="p{i}"]')
        L += ["", f'[node name="Demo_{self.a.name}" type="Node2D"]', ""]
        for lname, cells in self.layers.items():
            b = bytearray(struct.pack("<H", 0))
            for (x, y), (src, ax, ay) in sorted(cells.items()):
                b += struct.pack("<hhHHHH", x, y, src, ax, ay, 0)
            L += [f'[node name="{lname}" type="TileMapLayer" parent="."]',
                  f'tile_map_data = PackedByteArray("{base64.b64encode(bytes(b)).decode()}")',
                  'tile_set = ExtResource("1")', ""]
        for i, (_, x, y, row) in enumerate(self.people):
            L += [f'[node name="Person{i}" type="Sprite2D" parent="."]',
                  f"position = Vector2({x * T}, {y * T - 4})", f'texture = ExtResource("p{i}")', "centered = false",
                  "region_enabled = true", f"region_rect = Rect2(32, {row * T}, 32, 32)", ""]
        return "\n".join(L)


def img(a):
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")


def write(path, data):
    full = os.path.join(ROOT, path)
    guard.check_writable(full)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    if isinstance(data, Image.Image):
        data.save(full)
    else:
        with open(full, "w", encoding="utf-8", newline="\n") as f:
            f.write(data)
    guard.record(full)


def build_area(module):
    """An area with every frame of its objects, and its demo."""
    area, demo = module.build(Area)
    for f in range(1, tilekit.FRAMES):
        tilekit.FRAME = f
        later, _ = module.build(Area)
        for n, o in area.objects.items():
            o.setdefault("frames", []).append(later.objects[n]["tile"])
    tilekit.FRAME = 0
    return area, demo


def catalogue(area, sheet):
    """The object sheet at 2x on a checked background, with each object framed and named."""
    s = 2
    im = Image.new("RGBA", (sheet.width * s, sheet.height * s), (74, 84, 100, 255))
    im.alpha_composite(sheet.resize(im.size, Image.NEAREST))
    d = ImageDraw.Draw(im)
    for n, (x, y, w, h) in area.pos.items():
        k = T * s
        d.rectangle((x * k, y * k, (x + w) * k - 1, (y + h) * k - 1), outline=(120, 132, 150, 255))
        d.text((x * k + 3, y * k + 1), n, fill=(255, 255, 255, 255), stroke_width=1, stroke_fill=(0, 0, 0, 255))
    return im


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("areas", nargs="*")
    ap.add_argument("--preview")
    a = ap.parse_args()
    for name in a.areas or AREAS:
        area, demo_fn = build_area(importlib.import_module(name))
        area.pos = area.layout()
        terr, objs = area.terrain_sheet(), area.object_sheet(area.pos)
        demo = demo_fn(Demo)
        write(f"assets/tilesets/areas/{name}_terrain.png", terr)
        write(f"assets/tilesets/areas/{name}_objects.png", objs)
        write(f"resources/tilesets/area_{name}.tres", area.tres(area.pos))
        write(f"tests/tiles/demo_{name}.tscn", demo.scene())
        print(f"{name}: {len(area.terrains)} terrains, {len(area.objects)} objects")
        if a.preview:
            os.makedirs(a.preview, exist_ok=True)
            p = demo.picture(terr, objs)
            p.resize((p.width * 2, p.height * 2), Image.NEAREST).convert("RGB").save(f"{a.preview}/{name}_demo.png")
            catalogue(area, objs.crop((0, 0, COLS * T, objs.height))).convert("RGB").save(f"{a.preview}/{name}_catalogue.png")


if __name__ == "__main__":
    main()
