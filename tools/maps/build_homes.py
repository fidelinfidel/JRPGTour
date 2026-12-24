"""Builds the viewers' homes, once: six in Onett (maps 34-39, RPG Maker's indoor tiles) and six in the big city
(maps 40-45, the city tileset). Who lives where is in viewers.csv (see place_viewers.py).

    python tools/maps/build_homes.py [--preview DIR]

After this the maps belong to Godot's tile editor: a map saved there (or given viewers by place_viewers.py) is never
overwritten. To start one again, delete its .tscn and .json, run this (it only makes the missing ones), then place_viewers.py.
"""
import argparse
import base64
import json
import os
import struct

from PIL import Image

from build_city import Street
from mapkit import picture, write, Room
from maptiles import path

B, C = 5, 6     # Inside_B and Inside_C in tileset_03
# name: (sheet, column, row, width, height)
THINGS = {
    "pink bed": (B, 0, 10, 1, 2), "big bed": (B, 1, 10, 2, 2), "green bed": (B, 3, 10, 1, 2), "tan bed": (B, 4, 10, 1, 2), "straw bed": (B, 5, 10, 1, 2),
    "cupboard": (B, 0, 6, 1, 2), "wardrobe": (B, 2, 6, 1, 2), "drawers": (B, 3, 6, 1, 2), "dishes": (B, 4, 6, 1, 2), "wine shelf": (B, 5, 6, 1, 2),
    "bread shelf": (B, 0, 8, 1, 2), "goods": (B, 1, 8, 1, 2), "folders": (B, 2, 8, 1, 2), "books": (B, 5, 8, 1, 2), "wide books": (B, 6, 8, 2, 2),
    "brick stove": (B, 12, 0, 1, 2), "grey stove": (B, 11, 0, 1, 2),
    "window": (B, 0, 2, 1, 1), "curtains": (B, 1, 2, 1, 1), "blue curtains": (B, 1, 4, 1, 2), "tall window": (B, 0, 4, 1, 2),
    "clock": (B, 8, 4, 1, 2), "mirror": (B, 9, 4, 1, 2), "map": (B, 12, 4, 2, 1), "landscape": (B, 14, 4, 2, 1),
    "portrait": (B, 12, 5, 1, 1), "lady": (B, 13, 5, 1, 1), "flower picture": (B, 14, 5, 1, 1), "note": (B, 10, 4, 1, 1),
    "round table": (B, 0, 12, 1, 1), "white table": (B, 2, 12, 1, 1), "purple table": (B, 3, 12, 1, 1), "table": (B, 4, 12, 1, 1),
    "stool": (B, 0, 13, 1, 1), "red stool": (B, 1, 13, 1, 1), "bench": (B, 2, 13, 1, 1), "crystal ball": (B, 3, 13, 1, 1), "flower table": (B, 4, 13, 1, 1),
    "cooker": (B, 0, 14, 1, 1), "sink": (B, 1, 14, 1, 1), "worktop": (B, 2, 14, 1, 1), "chopping board": (B, 3, 14, 1, 1), "basin": (B, 4, 14, 1, 1),
    "piano": (B, 5, 12, 3, 2), "organ": (B, 5, 14, 3, 2),
    "pot": (B, 8, 9, 1, 1), "barrel": (B, 9, 10, 1, 1), "crate": (B, 11, 14, 1, 1), "sack": (B, 8, 15, 1, 1), "apples": (B, 9, 12, 1, 2),
    "shield": (C, 10, 1, 1, 1), "swords": (C, 10, 0, 1, 1), "axes": (C, 11, 0, 1, 1), "silver armour": (C, 8, 4, 1, 1), "gold armour": (C, 9, 4, 1, 1), "robe": (C, 13, 4, 1, 1),
    "dinner": (C, 1, 4, 1, 1), "cake": (C, 5, 4, 1, 1), "pie": (C, 4, 5, 1, 1), "open book": (C, 4, 7, 1, 1), "maps": (C, 4, 9, 1, 1), "papers": (C, 0, 9, 1, 1),
    "bouquet": (C, 4, 10, 1, 1), "tulips": (C, 5, 10, 1, 1), "bush": (C, 6, 10, 1, 1), "roses": (C, 7, 10, 1, 1),
    "bear": (C, 0, 14, 1, 1), "pink bear": (C, 1, 14, 1, 1), "blue bear": (C, 2, 14, 1, 1), "toys": (C, 4, 14, 1, 1), "toys 2": (C, 5, 14, 1, 1), "presents": (C, 6, 14, 1, 1), "globe": (C, 7, 14, 1, 1),
    "wool": (C, 4, 13, 1, 1), "wool 2": (C, 6, 13, 1, 1), "chest": (C, 0, 11, 1, 1),
}
GROUND2 = {"round table", "white table", "purple table", "table"}   # so that food and books can stand on them
RUGS = {"straw": 2, "blue": 10, "green": 19, "red": 26, "purple": 27}


class House:
    """A room like Onett's drugstore and inn: a rim, a two-tile back wall, a floor, and a doorway at the bottom.
    The floor runs from (4, 5); wall and rim are kinds of Inside_A4, floor a tile of Inside_A5."""
    def __init__(self, map_id, title, w, d, door, wall, floor, back):
        """back: where the doorway leads, as the scene's file knows it"""
        self.id, self.title, self.fw, self.fd, self.door = map_id, title, w, d, door
        self.w, self.h = w + 8, d + 9
        self.layers = {k: {} for k in ("Ground", "Ground2", "Shadows", "Upper")}
        g, sh = self.layers["Ground"], self.layers["Shadows"]
        rim, face = wall, wall + 8
        for y in range(self.h):
            for x in range(self.w):
                g[x, y] = (4, 0, 0)
        l, r, b = 3, 4 + w, 5 + d       # the rim's columns and its bottom row
        for x in range(l + 1, r):
            g[x, 2], g[x, 3], g[x, 4] = (3, 33, rim), (3, 2, face), (3, 8, face)
            for y in range(5, b): g[x, y] = (4, *floor)
            g[x, b], g[x, b + 1], g[x, b + 2] = (3, 33, rim), (3, 2, face), (3, 8, face)
        for y in range(3, b): g[l, y] = g[r, y] = (3, 32, rim)
        g[l, 2], g[r, 2], g[l, b], g[r, b] = (3, 35, rim), (3, 37, rim), (3, 41, rim), (3, 39, rim)
        for y, left, right in ((b + 1, 3, 6), (b + 2, 9, 12)):
            g[l, y], g[r, y] = (3, left, face), (3, right, face)
            g[door - 1, y], g[door + 1, y] = (3, right, face), (3, left, face)
            sh[door, y] = (9, 5, 0)
        g[door - 1, b], g[door + 1, b] = (3, 45, rim), (3, 43, rim)
        for y in (b, b + 1, b + 2): g[door, y] = (4, *floor)
        for y in range(5, b): sh[4, y] = (9, 5, 0)
        self.exit = (door, b + 2)

    def put(self, name, *spots):
        """Things that hang on the wall go on rows 3-4; tall furniture against it stands on rows 4-5."""
        s, ax, ay, w, h = THINGS[name]
        layer = self.layers["Ground2" if name in GROUND2 else "Upper"]
        for x, y in spots:
            for j in range(h):
                for i in range(w): layer[x + i, y + j] = (s, ax + i, ay + j)

    def rug(self, kind, x, y, w, h):
        shape = {(0, 0): 34, (1, 0): 20, (2, 0): 36, (0, 1): 16, (1, 1): 0, (2, 1): 24, (0, 2): 40, (1, 2): 28, (2, 2): 38}
        side = lambda i, n: 0 if i == 0 else 2 if i == n - 1 else 1
        for j in range(h):
            for i in range(w): self.layers["Ground2"][x + i, y + j] = (1, shape[side(i, w), side(j, h)], RUGS[kind])

    def scene(self):
        text = ('[gd_scene load_steps=3 format=3]\n\n[ext_resource type="Script" path="res://scripts/map/GameMap.cs" id="1"]\n'
                '[ext_resource type="TileSet" path="res://resources/tilesets/tileset_03.tres" id="2"]\n\n'
                f'[node name="Map{self.id:03}" type="Node2D"]\nscript = ExtResource("1")\nMapId = {self.id}\n\n')
        for name, cells in self.layers.items():
            raw = struct.pack("<H", 0) + b"".join(struct.pack("<hhHHHH", x, y, *t, 0) for (x, y), t in sorted(cells.items(), key=lambda c: (c[0][1], c[0][0])))
            text += f'[node name="{name}" type="TileMapLayer" parent="."]\ntile_map_data = PackedByteArray("{base64.b64encode(raw).decode()}")\ntile_set = ExtResource("2")\n\n'
        return text + '[node name="Characters" type="Node2D" parent="."]\ny_sort_enabled = true\n'

    def data(self, parent):
        class Plain:        # just enough of a mapkit Room to write its events and settings
            pass
        r = Plain()
        r.id, r.title, r.scenes, r.w, r.h, r.regions, r.events = self.id, self.title, "homes", self.w, self.h, {}, []
        Room.event(r, "Exit", *self.exit, touch=True, solid=False)
        return Room.data(r, [], parent)

    def picture(self):
        files = {1: "baked/Inside_A2", 3: "baked/Inside_A4", 4: "Inside_A5", 5: "Inside_B", 6: "Inside_C", 9: "shadow"}
        sheets = {k: Image.open(path(f"assets/tilesets/{v}.png")).convert("RGBA") for k, v in files.items()}
        im = Image.new("RGBA", (self.w * 32, self.h * 32))
        for cells in self.layers.values():
            for (x, y), (s, ax, ay) in cells.items():
                im.alpha_composite(sheets[s].crop((ax * 32, ay * 32, ax * 32 + 32, ay * 32 + 32)), (x * 32, y * 32))
        return im


def onett():
    # the family flat, in the west apartments
    a = House(34, "OnettHomeWest", 13, 7, 10, 32, (0, 4), None)
    a.put("curtains", (6, 3), (12, 3)); a.put("clock", (9, 3)); a.put("pink bed", (4, 5), (6, 5)); a.put("drawers", (5, 4)); a.put("dishes", (16, 4))
    a.put("cooker", (13, 5)); a.put("sink", (14, 5)); a.put("worktop", (15, 5)); a.rug("green", 11, 7, 5, 4)
    a.put("table", (13, 8), (13, 9)); a.put("dinner", (13, 8)); a.put("pie", (13, 9)); a.put("stool", (12, 8), (12, 9), (14, 8), (14, 9)); a.put("bear", (4, 8)); a.put("toys", (5, 8)); a.put("bush", (4, 11), (16, 11))
    # a reader's flat, below it
    b = House(35, "OnettHomeBrown", 11, 7, 9, 24 - 8, (1, 2), None)
    b.put("wide books", (4, 4), (6, 4), (11, 4)); b.put("books", (13, 4)); b.put("window", (9, 3)); b.rug("red", 8, 7, 4, 3)
    b.put("round table", (9, 8)); b.put("open book", (9, 8)); b.put("red stool", (8, 8), (10, 8)); b.put("globe", (14, 5)); b.put("tan bed", (4, 9)); b.put("papers", (13, 9)); b.put("tulips", (14, 11))
    # a music room, in the stone house of the east block
    c = House(36, "OnettHomeStone", 13, 8, 10, 34, (0, 2), None)
    c.put("blue curtains", (5, 3), (15, 3)); c.put("landscape", (9, 3)); c.rug("blue", 8, 7, 6, 4); c.put("piano", (9, 7)); c.put("bench", (10, 9)); c.put("organ", (4, 9))
    c.put("wardrobe", (12, 4)); c.put("green bed", (16, 5)); c.put("purple table", (15, 9)); c.put("bouquet", (15, 9)); c.put("stool", (14, 9), (16, 9)); c.put("roses", (4, 12), (16, 12)); c.put("goods", (7, 4))
    # a collector's den, next door
    d = House(37, "OnettHomeEast", 11, 7, 9, 35, (5, 2), None)
    d.put("swords", (5, 3)); d.put("shield", (6, 3)); d.put("axes", (7, 3)); d.put("map", (10, 3)); d.put("silver armour", (4, 5)); d.put("gold armour", (6, 5)); d.put("robe", (8, 5)); d.put("chest", (13, 5), (14, 5))
    d.rug("purple", 7, 7, 5, 3); d.put("table", (9, 8)); d.put("maps", (9, 8)); d.put("stool", (8, 8), (10, 8)); d.put("straw bed", (14, 8)); d.put("barrel", (4, 11)); d.put("crate", (5, 11), (4, 10)); d.put("pot", (14, 11))
    # a big kitchen, in the pink house on the south street
    e = House(38, "OnettHomePink", 13, 8, 10, 32, (2, 4), None)
    e.put("curtains", (8, 3), (12, 3)); e.put("cooker", (4, 5)); e.put("chopping board", (5, 5)); e.put("sink", (6, 5)); e.put("worktop", (7, 5)); e.put("dishes", (9, 4)); e.put("bread shelf", (10, 4)); e.put("wine shelf", (14, 4)); e.put("brick stove", (16, 4))
    e.rug("straw", 7, 8, 7, 3); e.put("white table", (9, 9), (10, 9), (11, 9)); e.put("cake", (10, 9)); e.put("dinner", (9, 9)); e.put("pie", (11, 9)); e.put("stool", (8, 9), (12, 9)); e.put("sack", (4, 11), (4, 12)); e.put("apples", (16, 10)); e.put("bouquet", (16, 12))
    # a craft room, in the yellow house
    f = House(39, "OnettHomeYellow", 11, 7, 9, 39, (0, 6), None)
    f.put("tall window", (6, 3), (12, 3)); f.put("flower picture", (9, 3)); f.put("mirror", (14, 3)); f.put("folders", (4, 4)); f.put("goods", (5, 4)); f.put("big bed", (13, 7))
    f.rug("blue", 6, 7, 5, 3); f.put("table", (8, 8)); f.put("wool", (8, 8)); f.put("stool", (7, 8), (9, 8)); f.put("wool 2", (4, 7)); f.put("blue bear", (4, 11)); f.put("pink bear", (5, 11)); f.put("presents", (14, 11)); f.put("grey stove", (10, 4))
    return a, b, c, d, e, f


class Home(Street):
    def __init__(self, map_id, title, w, d, floor="Floorboards", wall="timber wall"):
        door = 3 + w // 2
        super().__init__(map_id, title, max(17, w + 6), max(13, d + 7), [(3, 5, w, d), (door, 5 + d, 1, 1)])
        self.scenes = "homes"
        self.cells(floor, self.floor); self.walls(wall)
        self.put("doormat", door, 4 + d, "Ground2")
        self.event("Exit", door, 5 + d, touch=True, solid=False)


def city():
    a = Home(40, "CityHomeMoss", 11, 7)         # the green-roofed house on Market Street
    a.put("stove", 3, 4); a.put("goods shelf", 5, 4); a.put("tall clock", 9, 3); a.put("bed", 12, 5); a.put("wardrobe", 10, 4)
    a.put("rug", 7, 8, "Ground2"); a.put("round table", 5, 8); a.put("stool", 4, 9); a.put("stool", 7, 9); a.put("couch", 11, 9); a.put("barrel", 3, 11)
    b = Home(41, "CityHomeEast", 13, 7, wall="brick wall")      # the east tenement
    b.put("bed", 3, 5); b.put("bed", 5, 5); b.put("bed", 7, 5); b.put("wardrobe", 9, 4); b.put("stove", 13, 4); b.put("washing line", 4, 9); b.put("round table", 12, 8); b.put("stool", 11, 9); b.put("stool", 14, 9); b.put("crate", 15, 11); b.put("sacks", 14, 11)
    c = Home(42, "CityHomeChapel", 11, 7, "Flagstones", "stone wall")   # the stone house by the temple
    c.put("bookshelf", 3, 4); c.put("bookshelf", 11, 4); c.put("fireplace", 7, 3); c.put("candelabra", 6, 5); c.put("candelabra", 10, 5); c.put("rug", 7, 8, "Ground2"); c.put("pew", 3, 9); c.put("round table", 11, 8); c.put("stool", 10, 9); c.put("bed", 3, 10)
    d = Home(43, "CityHomeStairs", 13, 7)       # the south-east tenement on Temple Square
    d.put("piano", 3, 5); d.put("stool", 4, 7); d.put("goods shelf", 7, 4); d.put("dartboard", 11, 3); d.put("bed", 14, 5); d.put("bed", 13, 5); d.put("round table", 8, 8); d.put("stool", 7, 9); d.put("stool", 10, 9); d.put("couch", 13, 9); d.put("crate", 3, 11); d.put("barrel", 4, 11)
    e = Home(44, "CityHomeShack", 11, 6, wall="iron wall")      # the shack that smells of soup, in Tin Row
    e.put("stove", 7, 4); e.put("old mattress", 3, 5); e.put("old mattress", 5, 5); e.put("scrap heap", 11, 5); e.put("fire drum", 4, 8); e.put("round table", 10, 8); e.put("stool", 9, 9); e.put("stool", 12, 9); e.put("copper drum", 3, 10); e.put("sacks", 13, 10); e.put("cracks", 6, 8, "Ground2")
    f = Home(45, "CityHomeVilla", 13, 7)        # the rose-roofed villa on Topside
    f.put("trophy case", 3, 4); f.put("mayor portrait", 7, 3); f.put("bookshelf", 13, 4); f.put("tall clock", 11, 3); f.put("piano", 12, 8); f.put("stool", 13, 10); f.put("rug", 8, 8, "Ground2"); f.put("couch", 3, 8); f.put("candelabra", 3, 10); f.put("candelabra", 15, 10)
    return (a, 22), (b, 22), (c, 25), (d, 25), (e, 28), (f, 32)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    rooms = [(h, h.data(14), h.picture()) for h in onett()]
    for r, parent in city():
        r.check((3 + (max(x for x, _ in r.floor) - 2) // 2, max(y for _, y in r.floor) - 1))
        rooms.append((r, r.data([], parent), picture(r, 1)))
    for r, data, pic in rooms:
        if a.preview: pic.convert("RGB").save(f"{a.preview}/home{r.id}.png")
        if os.path.exists(path(f"data/maps/Map{r.id:03}.json")): continue     # already built; only missing homes are made
        write(f"scenes/maps/Map{r.id:03}.tscn", r.scene())
        write(f"data/maps/Map{r.id:03}.json", json.dumps(data, indent=1))


if __name__ == "__main__":
    main()
