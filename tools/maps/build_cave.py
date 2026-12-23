"""Builds the first four rooms of the dungeon 1 cave (maps 17-20) from the heist tileset, once.

    python tools/maps/build_cave.py [--preview DIR]

After this the maps belong to Godot's tile editor: a map saved there (or edited by hand) is never overwritten.
Region 1 marks tiles where random battles can happen. "dex_games" in a map's JSON lists the tour games fought in
that room; nothing reads either yet, they are there for the battle system.
"""
import argparse
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TILES = os.path.join(HERE, "..", "tiles")
for p in (TILES, os.path.join(TILES, "areas"), os.path.join(HERE, "..", "sprites")):
    sys.path.insert(0, p)
from build_tiles import Area, Demo, ROOT, write  # noqa: E402
import heist  # noqa: E402
from PIL import Image  # noqa: E402

AREA, _ = heist.build(Area)
AREA.pos = json.load(open(os.path.join(TILES, "layout", "heist.json")))     # read only: the tileset stays as it is
FLAGS = {(x + i, y + j): AREA.cell_flag(AREA.objects[n], j)
         for n, (x, y, w, h) in AREA.pos.items() for j in range(h) for i in range(w)}
TITLES = {17: "PersonaCaveEntrance", 18: "PersonaCavePalaceHall", 19: "PersonaCaveSideRoom", 20: "PersonaCaveThroneRoom"}


class Room(Demo):
    def __init__(self, map_id, w, h, floor):
        super().__init__(AREA, w, h)
        self.id, self.events, self.regions = map_id, [], {}
        self.floor = {(x + i, y + j) for x, y, fw, fh in floor for i in range(fw) for j in range(fh)}

    def cells(self, name, cells, layer="Ground"):
        """Paint a terrain on a set of cells."""
        self.terrain(name, [(x, y, 1, 1) for x, y in cells], layer)

    def walls(self, name):
        """A two-tile wall face above every top edge of the floor."""
        tops = {(x, y - 1) for x, y in self.floor if (x, y - 1) not in self.floor}
        px, py, _, h = AREA.pos[name]
        for x, y in tops:
            c = 0 if (x - 1, y) not in tops else 2 if (x + 1, y) not in tops else 1
            for j in range(h):
                assert (x, y - j) not in self.floor, f"map {self.id}: wall over floor at {x},{y - j}"
                self.layers["Ground2"][(x, y - j)] = (1, px + c, py + h - 1 - j)

    def zone(self, x, y, w, h):
        self.regions.update({(x + i, y + j): 1 for i in range(w) for j in range(h) if (x + i, y + j) in self.floor})

    def event(self, name, x, y, touch=False, solid=True, sprite=("", 0), once=False):
        def page(cond, sprite, run):
            lst = [cmd(108, [f"scene: persona_cave ~ {TITLES[self.id]}_{name}_p0"])] if run else []
            return {"_class": "RPG::Event::Page",
                    "condition": {"_class": "RPG::Event::Page::Condition", "switch1_valid": False, "switch2_valid": False,
                                  "variable_valid": False, "self_switch_valid": cond, "item_valid": False, "actor_valid": False,
                                  "switch1_id": 1, "switch2_id": 1, "variable_id": 1, "variable_value": 0,
                                  "self_switch_ch": "A", "item_id": 1, "actor_id": 1},
                    "graphic": {"_class": "RPG::Event::Page::Graphic", "tile_id": 0, "character_name": sprite[0],
                                "character_index": sprite[1], "direction": 2, "pattern": 1},
                    "move_type": 0, "move_speed": 3, "move_frequency": 3,
                    "move_route": {"_class": "RPG::MoveRoute", "repeat": True, "skippable": False, "wait": False,
                                   "list": [{"_class": "RPG::MoveCommand", "code": c, "parameters": []} for c in (25, 0)]},
                    "walk_anime": True, "step_anime": bool(sprite[0]), "direction_fix": False, "through": not run,
                    "priority_type": 1 if solid and run else 0, "trigger": 1 if touch else 0, "list": lst + [cmd(0, [])]}
        pages = [page(False, sprite, True)] + ([page(True, ("", 0), False)] if once else [])
        self.events.append({"_class": "RPG::Event", "id": len(self.events) + 1, "name": name, "x": x, "y": y, "pages": pages})

    # -- checks --
    def passable(self, x, y):
        for layer in ("Upper", "Ground2", "Ground"):
            c = self.layers[layer].get((x, y))
            if c is None:
                continue
            f = AREA.terrains[c[2]]["flag"] if c[0] == 0 else FLAGS[c[1:]]
            if not f & 0x10:
                return not f & 0x0F
        return False

    def check(self, start):
        block = {(e["x"], e["y"]) for e in self.events if e["pages"][0]["priority_type"] == 1}
        seen, todo = {start}, [start]
        assert self.passable(*start), f"map {self.id}: start {start} is blocked"
        while todo:
            x, y = todo.pop()
            for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if n not in seen and n not in block and self.passable(*n):
                    seen.add(n)
                    todo.append(n)
        for e in self.events:
            x, y = e["x"], e["y"]
            near = {(x, y)} if (x, y) not in block else {(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)}
            assert near & seen, f"map {self.id}: {e['name']} can't be reached"
        lost = {c for c in self.floor if self.passable(*c)} - seen - block
        print(f"map {self.id}: {len(seen)} tiles reachable, cut off: {sorted(lost)}")
        assert all(0 <= x < self.w and 0 <= y < self.h for x, y in seen)

    # -- output --
    def scene(self):
        text = super().scene()
        text = text.replace(f'[ext_resource type="TileSet" path="res://resources/tilesets/area_{AREA.name}.tres" id="1"]',
                            f'[ext_resource type="Script" path="res://scripts/map/GameMap.cs" id="2"]\n'
                            f'[ext_resource type="TileSet" path="res://resources/tilesets/area_{AREA.name}.tres" id="1"]')
        text = text.replace("load_steps=2", "load_steps=3")
        text = text.replace(f'[node name="Demo_{AREA.name}" type="Node2D"]\n',
                            f'[node name="Map{self.id:03}" type="Node2D"]\nscript = ExtResource("2")\nMapId = {self.id}\n')
        shadows = '[node name="Shadows" type="TileMapLayer" parent="."]\ntile_set = ExtResource("1")\n\n'
        text = text.replace('[node name="Upper"', shadows + '[node name="Upper"')
        return text + '[node name="Characters" type="Node2D" parent="."]\ny_sort_enabled = true\n'

    def data(self, games, parent):
        return {"parallax_name": "", "height": self.h, "parallax_sx": 0,
                "bgm": {"_class": "RPG::BGM", "name": "", "volume": 100, "pitch": 100}, "tileset_id": 0, "encounter_step": 30,
                "width": self.w, "bgs": {"_class": "RPG::BGS", "name": "", "volume": 80, "pitch": 100},
                "parallax_loop_y": False, "autoplay_bgm": False, "encounter_list": [], "autoplay_bgs": False,
                "parallax_show": False, "scroll_type": 0, "parallax_loop_x": False, "disable_dashing": False, "parallax_sy": 0,
                "display_name": "", "specify_battleback": False, "note": "", "battleback1_name": "", "battleback2_name": "",
                "id": self.id, "name": TITLES[self.id], "parent_id": parent, "dex_games": games,
                "regions": [self.regions.get((x, y), 0) for y in range(self.h) for x in range(self.w)], "events": self.events}


def cmd(code, params):
    return {"_class": "RPG::EventCommand", "indent": 0, "code": code, "parameters": params}


def entrance():
    r = Room(17, 28, 27, [(11, 20, 6, 6), (4, 17, 20, 4), (4, 9, 5, 9), (19, 9, 5, 9), (4, 8, 20, 4), (9, 4, 10, 5), (9, 9, 10, 5)])
    r.cells("Cave floor", r.floor)
    r.terrain("Chasm", [(10, 10, 8, 3)], "Ground2")
    r.walls("cave wall")
    r.put("palace door", 12, 1)
    r.put("war banner", 10, 4); r.put("war banner", 16, 4)
    r.put("candelabra", 11, 3); r.put("candelabra", 15, 3)
    r.put("stalagmites", 4, 8); r.put("stalagmites", 21, 8); r.put("stalagmite", 8, 16); r.put("stalagmite", 19, 7)
    r.put("ruby crystals", 4, 12); r.put("ruby crystals", 22, 18); r.put("boulders", 9, 17); r.put("boulders", 23, 13); r.put("boulders", 9, 8)
    r.put("mine cart", 5, 18)
    for x, y in ((11, 21), (11, 22), (16, 21), (4, 17), (5, 17), (23, 17), (23, 11), (18, 5)): r.put("barrel", x, y)
    r.put("crate", 16, 22); r.put("crate", 22, 17)
    r.put("scattered coins", 14, 7, "Ground2"); r.put("scattered coins", 12, 18, "Ground2"); r.put("calling card", 14, 5, "Ground2")
    r.zone(0, 0, 28, 20)
    r.event("PalaceDoor", 13, 3, touch=True)
    for i, x in enumerate((12, 13, 14, 15)): r.event(f"Exit{i + 1}", x, 25, touch=True, solid=False)
    r.check((13, 24))
    return r, list(range(1, 11)), 1


def hall():
    r = Room(18, 29, 26, [(3, 4, 23, 18), (12, 22, 5, 3)])
    r.cells("Checkered marble", r.floor)
    r.terrain("Red carpet", [(13, 4, 3, 21)], "Ground2")
    r.walls("palace wall")
    r.put("palace door", 13, 1)
    r.put("palace door", 21, 1)
    r.put("painting storm", 4, 2); r.put("painting king", 8, 2); r.put("painting mask", 18, 2); r.put("security camera", 11, 2); r.put("security camera", 24, 2)
    # low walls split the hall into side rooms
    for x0 in (3, 20):
        px, py, _, _ = AREA.pos["palace wall"]
        for i in range(6):
            for j in range(2): r.layers["Ground2"][(x0 + i, 11 + j)] = (1, px + (0 if i == 0 else 2 if i == 5 else 1), py + j)
    for y in (6, 13, 17): r.put("palace pillar", 11, y); r.put("palace pillar", 17, y)
    r.put("chandelier", 13, 8); r.put("chandelier", 13, 15)
    r.put("treasure heap", 4, 5); r.put("safe", 3, 6); r.put("scattered coins", 7, 7, "Ground2"); r.put("scattered coins", 5, 8, "Ground2")
    r.put("velvet rope", 4, 9)
    r.put("mask statue", 24, 4); r.put("candelabra", 19, 4); r.put("candelabra", 9, 4)
    r.put("war map table", 21, 7)
    for x in (4, 5, 7, 8): r.put("slot machine", x, 13)
    r.put("roulette table", 4, 17); r.put("roulette table", 7, 19)
    for x in (20, 22, 24): r.put("gem display", x, 13)
    r.put("velvet rope", 20, 16); r.put("velvet rope", 23, 16)
    r.put("mask statue", 23, 18)
    for x, y in ((3, 21), (4, 21), (3, 20), (25, 21), (3, 10), (25, 10), (20, 21)): r.put("barrel", x, y)
    r.zone(3, 4, 23, 17)
    r.event("ThroneDoor", 14, 3, touch=True)
    r.event("SideDoor", 22, 3, touch=True)
    for i, x in enumerate((12, 13, 14, 15, 16)): r.event(f"Exit{i + 1}", x, 24, touch=True, solid=False)
    r.check((14, 23))
    return r, list(range(11, 25)) + [26, 27], 17


def side():
    r = Room(19, 19, 15, [(2, 4, 15, 8), (8, 12, 3, 2)])
    r.cells("Cave floor", r.floor)
    r.walls("cave wall")
    for x, y in ((2, 4), (3, 4), (4, 4), (2, 5), (3, 5), (2, 6), (14, 4), (15, 4), (16, 4), (16, 5), (2, 10), (2, 11), (3, 11), (5, 11),
                 (13, 11), (15, 11), (16, 11), (16, 10), (16, 9), (6, 4)): r.put("barrel", x, y)
    r.put("crate", 15, 5); r.put("crate", 4, 11); r.put("crate", 14, 11); r.put("safe", 12, 4)
    r.put("treasure heap", 13, 7); r.put("stalagmites", 4, 7); r.put("ruby crystals", 7, 3)
    r.put("scattered coins", 12, 9, "Ground2"); r.put("scattered coins", 10, 6, "Ground2")
    r.zone(2, 4, 15, 8)
    r.event("Quest64", 9, 6, sprite=("Monster2", 0), once=True)
    r.event("BarrelChan", 5, 11)
    for i, x in enumerate((8, 9, 10)): r.event(f"Exit{i + 1}", x, 13, touch=True, solid=False)
    r.check((9, 12))
    return r, [28, 29, 30, 31, 32, 33, 35], 18


def throne():
    r = Room(20, 22, 22, [(3, 4, 16, 14), (9, 18, 4, 3)])
    r.cells("Checkered marble", r.floor)
    r.terrain("Red carpet", [(9, 6, 4, 15)], "Ground2")
    r.walls("palace wall")
    r.put("stage curtain", 3, 1); r.put("stage curtain", 15, 1)
    r.put("wall calendar", 13, 2); r.put("painting mask", 7, 2)
    r.put("villain throne", 10, 3)
    for x in (8, 13): r.put("candelabra", x, 4)
    for y in (6, 10, 14): r.put("palace pillar", 7, y); r.put("palace pillar", 14, y)
    r.put("mask statue", 4, 7); r.put("mask statue", 16, 7)
    r.put("treasure heap", 3, 12); r.put("treasure heap", 16, 12); r.put("scattered coins", 6, 14, "Ground2"); r.put("scattered coins", 15, 14, "Ground2")
    for x, y in ((3, 17), (4, 17), (18, 17), (18, 16)): r.put("barrel", x, y)
    r.event("Persona5", 10, 7, sprite=("Monster1", 0), once=True)
    for i, x in enumerate((9, 10, 11, 12)): r.event(f"Exit{i + 1}", x, 20, touch=True, solid=False)
    r.check((10, 19))
    return r, [], 18


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    rooms = [f() for f in (entrance, hall, side, throne)]
    for r, games, parent in rooms:
        write(f"scenes/maps/Map{r.id:03}.tscn", r.scene())
        write(f"data/maps/Map{r.id:03}.json", json.dumps(r.data(games, parent), indent=1))
        if a.preview:
            terr, objs = (Image.open(os.path.join(ROOT, f"assets/tilesets/areas/heist_{k}.png")).convert("RGBA") for k in ("terrain", "objects"))
            p = r.picture(terr, objs)
            p.resize((p.width * 2, p.height * 2), Image.NEAREST).convert("RGB").save(f"{a.preview}/map{r.id:03}.png")


if __name__ == "__main__":
    main()
