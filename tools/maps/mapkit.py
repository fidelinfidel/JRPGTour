"""Shared by the map builders (build_cave.py, build_city.py): a room painted from an area tileset, with its events,
walkability checks and output as a map scene plus its JSON."""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TILES = os.path.join(HERE, "..", "tiles")
for p in (TILES, os.path.join(TILES, "areas"), os.path.join(HERE, "..", "sprites")):
    sys.path.insert(0, p)
from build_tiles import Area, Demo, ROOT, write  # noqa: E402
from PIL import Image  # noqa: E402


def load_area(module):
    """An area's tiles at the places its tileset has them. Read only: the tileset stays as it is."""
    area, _ = module.build(Area)
    area.pos = json.load(open(os.path.join(TILES, "layout", area.name + ".json")))
    area.flags = {(x + i, y + j): area.cell_flag(area.objects[n], j)
                  for n, (x, y, w, h) in area.pos.items() for j in range(h) for i in range(w)}
    return area


class Room(Demo):
    def __init__(self, area, map_id, title, scenes, w, h, floor):
        """title: the map's name. scenes: the .dialogue file its events use."""
        super().__init__(area, w, h)
        self.id, self.title, self.scenes, self.events, self.regions = map_id, title, scenes, [], {}
        self.floor = {(x + i, y + j) for x, y, fw, fh in floor for i in range(fw) for j in range(fh)}

    def cells(self, name, cells, layer="Ground"):
        """Paint a terrain on a set of cells."""
        self.terrain(name, [(x, y, 1, 1) for x, y in cells], layer)

    def walls(self, name):
        """A two-tile wall face above every top edge of the floor."""
        tops = {(x, y - 1) for x, y in self.floor if (x, y - 1) not in self.floor}
        px, py, _, h = self.a.pos[name]
        for x, y in tops:
            c = 0 if (x - 1, y) not in tops else 2 if (x + 1, y) not in tops else 1
            for j in range(h):
                assert (x, y - j) not in self.floor, f"map {self.id}: wall over floor at {x},{y - j}"
                self.layers["Ground2"][(x, y - j)] = (1, px + c, py + h - 1 - j)

    def zone(self, x, y, w, h):
        self.regions.update({(x + i, y + j): 1 for i in range(w) for j in range(h) if (x + i, y + j) in self.floor})

    def event(self, name, x, y, touch=False, solid=True, sprite=("", 0), once=False, facing=2, walk="", scene=True,
              gone=0, fixed=False, later=None, animate=False):
        """once: gone after self flag A. gone: number of the story flag (system.tres) that takes it away. scene=False:
        nothing to say. fixed: never turns to face the player.
        animate: plays its walking frames while standing still (monsters; people stand still).
        later: (story flag number, sprite) it looks like from then on.
        walk: a short round of steps, over and over, such as "RRRLLL" (stops while something is in the way)."""
        steps = [c for s in walk for c in ((" DLRU".index(s), []), (15, [40]))]
        def page(cond, sprite, run, flag=0):
            lst = [cmd(108, [f"scene: {self.scenes} ~ {self.title}_{name}_p0"])] if run and scene else []
            return {"_class": "RPG::Event::Page",
                    "condition": {"_class": "RPG::Event::Page::Condition", "switch1_valid": flag > 0, "switch2_valid": False,
                                  "variable_valid": False, "self_switch_valid": cond, "item_valid": False, "actor_valid": False,
                                  "switch1_id": flag or 1, "switch2_id": 1, "variable_id": 1, "variable_value": 0,
                                  "self_switch_ch": "A", "item_id": 1, "actor_id": 1},
                    "graphic": {"_class": "RPG::Event::Page::Graphic", "tile_id": 0, "character_name": sprite[0],
                                "character_index": sprite[1], "direction": facing, "pattern": 1},
                    "move_type": 3 if walk and run else 0, "move_speed": 3, "move_frequency": 3,
                    "move_route": {"_class": "RPG::MoveRoute", "repeat": True, "skippable": False, "wait": False,
                                   "list": [{"_class": "RPG::MoveCommand", "code": c, "parameters": p} for c, p in (steps or [(25, [])]) + [(0, [])]]},
                    "walk_anime": True, "step_anime": animate and not flag, "direction_fix": fixed or flag > 0, "through": not run,
                    "priority_type": 1 if solid and run else 0, "trigger": 1 if touch else 0, "list": lst + [cmd(0, [])]}
        pages = [page(False, sprite, True)] + ([page(True, ("", 0), False)] if once else []) + (
            [page(False, ("", 0), False, gone)] if gone else []) + ([page(False, later[1], True, later[0])] if later else [])
        self.events.append({"_class": "RPG::Event", "id": len(self.events) + 1, "name": name, "x": x, "y": y, "pages": pages})

    # -- checks --
    def passable(self, x, y):
        for layer in ("Upper", "Ground2", "Ground"):
            c = self.layers[layer].get((x, y))
            if c is None:
                continue
            f = self.a.terrains[c[2]]["flag"] if c[0] == 0 else self.a.flags[c[1:]]
            if not f & 0x10:
                return not f & 0x0F
        return False

    def check(self, start, opened=""):
        """opened: events whose names start with this count as gone (a barrier that the story removes)."""
        block = {(e["x"], e["y"]) for e in self.events if e["pages"][0]["priority_type"] == 1
                 and not (opened and e["name"].startswith(opened))}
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
        text = text.replace(f'[ext_resource type="TileSet" path="res://resources/tilesets/area_{self.a.name}.tres" id="1"]',
                            f'[ext_resource type="Script" path="res://scripts/map/GameMap.cs" id="2"]\n'
                            f'[ext_resource type="TileSet" path="res://resources/tilesets/area_{self.a.name}.tres" id="1"]')
        text = text.replace("load_steps=2", "load_steps=3")
        text = text.replace(f'[node name="Demo_{self.a.name}" type="Node2D"]\n',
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
                "id": self.id, "name": self.title, "parent_id": parent, "dex_games": games,
                "regions": [self.regions.get((x, y), 0) for y in range(self.h) for x in range(self.w)], "events": self.events}


def cmd(code, params):
    return {"_class": "RPG::EventCommand", "indent": 0, "code": code, "parameters": params}


def save(rooms, preview=None):
    """Writes each room's scene and data (never over a map edited since), and a 2x picture of it into preview."""
    for r, data in rooms:
        write(f"scenes/maps/Map{r.id:03}.tscn", r.scene())
        write(f"data/maps/Map{r.id:03}.json", json.dumps(data, indent=1))
        if preview:
            picture(r).convert("RGB").save(f"{preview}/map{r.id:03}.png")


def picture(r, scale=2):
    terr, objs = (Image.open(os.path.join(ROOT, f"assets/tilesets/areas/{r.a.name}_{k}.png")).convert("RGBA") for k in ("terrain", "objects"))
    p = r.picture(terr, objs)
    return p.resize((p.width * scale, p.height * scale), Image.NEAREST)
