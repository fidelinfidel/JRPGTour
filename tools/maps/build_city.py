"""Builds the big city (maps 21-33) from the city tileset, once: South Gate, Market Street, Nakuri's branch shop,
Fidel's inn, Temple Square, the temple, The Works, Tin Row, the bar, Kolthor's forge,
the tenement flat, Topside and the mayor's office.

    python tools/maps/build_city.py [--preview DIR]

After this the maps belong to Godot's tile editor: a map saved there (or edited by hand) is never overwritten.
Poop that goes away is a map event, not a tile: story flag Dungeon2Cleared takes it off the streets. The barrier
before The Works is one too: WorksOpen (the temple scene) takes it away.
"""
import argparse

from mapkit import Room, load_area, save, write
import city
import tilekit
from common import poop
from PIL import Image
import numpy as np

AREA = load_area(city)
CLEARED = 12        # Dungeon2Cleared in data/database/system.tres
WORKS_OPEN = 13     # WorksOpen in the same list
POOP = "$!City_Poop"
BARRIER = "$!City_Barrier"
FOUNTAIN = "$!City_Fountain"
ROW = {"small": 2, "swirl": 4, "heap": 6, "splats": 8}     # a sprite sheet's rows are facings, so each row is another size


def poop_sheet():
    out = Image.new("RGBA", (288, 256))
    for j, i in enumerate((0, 1, 2)):
        for k in range(3):      # a heap covers its own tile and the one to its right, and its stink moves
            tilekit.FRAME = k
            im = Image.fromarray(np.clip(poop(i).px, 0, 255).astype(np.uint8), "RGBA")
            out.alpha_composite(im, (96 * k + 32, 64 * j + 64 - im.height))
    tilekit.FRAME = 0
    im = Image.fromarray(np.clip(AREA.objects["poop splats"]["tile"].px, 0, 255).astype(np.uint8), "RGBA")
    for k in range(3): out.alpha_composite(im, (96 * k + 32, 224))
    return out


def barrier_sheet():
    """The tileset's barricade as a sprite, on its own tile and the one to its right, the same in every frame."""
    out = Image.new("RGBA", (288, 256))
    im = Image.fromarray(np.clip(AREA.objects["barricade"]["tile"].px, 0, 255).astype(np.uint8), "RGBA")
    for j in range(4):
        for k in range(3): out.alpha_composite(im, (96 * k + 32, 64 * j))
    return out


def fountain_sheet():
    """The square's fountain running clean, to stand over the foul one: its own tile, one to the left and two to the right.
    Its three walking frames play 1-2-3-2, so the outer two match and the water runs through the middle one."""
    out = Image.new("RGBA", (480, 512))
    for k, frame in enumerate((0, 2, 0)):
        tilekit.FRAME = frame
        px = city.build(type(AREA))[0].objects["clean fountain"]["tile"].px
        im = Image.fromarray(np.clip(px, 0, 255).astype(np.uint8), "RGBA")
        for j in range(4): out.alpha_composite(im, (160 * k + 32, 128 * j))
    tilekit.FRAME = 0
    return out


class Street(Room):
    def __init__(self, map_id, title, w, h, floor=None):
        super().__init__(AREA, map_id, title, "big_city", w, h, floor or [(0, 0, w, h)])
        self.fronts = []

    def building(self, name, x, bottom, door, event):
        """A building standing on row `bottom`; walking into its door runs the event."""
        self.put(name, x, bottom - AREA.pos[name][3] + 1, "Ground2")
        self.event(event, x + door, bottom, touch=True)
        self.fronts.append((x + door, bottom + 1))

    def mess(self, kind, x, y, stays=False):
        n = sum(e["name"].startswith("Poop") for e in self.events) + 1
        self.event(f"Poop{n}", x, y, sprite=(POOP, 0), facing=ROW[kind], solid=kind != "splats", scene=False, fixed=True, gone=0 if stays else CLEARED, animate=kind == "heap")
        if kind == "heap":
            self.event(f"Poop{n}Side", x + 1, y, scene=False, fixed=True, gone=0 if stays else CLEARED)

    def exits(self, xs, y):
        for i, x in enumerate(xs): self.event(f"Exit{i + 1}", x, y, touch=True, solid=False)

    def scatter(self, name, *spots, layer="Upper"):
        for x, y in spots:
            if name == "poop splats": self.mess("splats", x, y); continue
            self.put(name, x, y, layer)


def gate():
    r = Street(21, "BigCityGate", 34, 26)
    r.terrain("Earth", [(0, 0, 34, 26)])
    r.terrain("Cobbles", [(15, 0, 3, 26), (6, 6, 9, 2), (3, 12, 28, 2), (18, 6, 1, 8)])
    r.terrain("Floorboards", [(20, 5, 13, 2)])
    r.wall("iron wall", 0, 0, 15); r.wall("iron wall", 18, 0, 16)
    # the station: a train that can't leave
    for x in range(34): r.put("rail track", x, 4, "Ground2")
    r.put("steam engine", 20, 2); r.put("train carriage", 26, 2); r.put("train carriage", 31, 2)
    r.mess("heap", 18, 4); r.mess("swirl", 13, 4)
    r.put("gas lamp", 20, 4 + 1); r.put("gas lamp", 32, 5)
    r.scatter("pew", (22, 5), (27, 5)); r.scatter("crate", (30, 6), (31, 6)); r.put("sacks", 26, 6)
    r.building("house clay", 24, 12 - 1, 1, "StationHouse"); r.building("house slate", 3, 11, 2, "House")
    r.put("boiler", 8, 9); r.put("copper pipe", 10, 10); r.put("steam vent", 12, 2); r.put("notice board", 29, 9)
    r.scatter("barrel", (1, 11), (2, 11), (1, 12), (22, 11)); r.put("dung cart", 9, 5); r.put("gas lamp", 14, 9); r.put("gas lamp", 18, 9)
    # the wall and the gate
    r.wall("stone wall", 0, 14, 13); r.wall("stone wall", 20, 14, 14)
    r.put("gate tower", 13, 11, "Ground2"); r.put("gate tower", 18, 11, "Ground2"); r.put("gate arch", 15, 13)
    # outside
    r.terrain("Sludge", [(25, 20, 7, 4), (27, 19, 4, 6)], "Ground2")
    r.put("coffee billboard", 21, 16); r.put("no poop sign", 13, 17); r.put("scrap heap", 1, 17); r.put("scrap heap", 5, 22); r.put("iron fence", 0, 20); r.put("iron fence", 3, 20)
    r.scatter("barrel", (8, 17), (9, 17), (31, 17)); r.scatter("crate", (10, 17),); r.put("copper drum", 23, 23); r.put("sacks", 11, 23)
    r.scatter("loose stones", (4, 18), (20, 22), (10, 20), (7, 7), layer="Ground2"); r.scatter("cracks", (16, 19), (17, 8), layer="Ground2"); r.scatter("poop splats", (14, 21), (18, 18), (16, 7), layer="Ground2")
    r.mess("heap", 10, 20); r.mess("swirl", 19, 21); r.mess("small", 14, 23); r.mess("small", 12, 13); r.mess("small", 23, 13)
    r.event("GuardLeft", 14, 16, sprite=("Actor4", 0)); r.event("GuardRight", 18, 16, sprite=("Actor4", 4))
    r.event("Driver", 21, 5, sprite=("Actor4", 6), facing=4); r.event("Passenger", 25, 6, sprite=("Actor5", 6), facing=4)
    r.event("Billboard", 22, 18); r.event("PoopSign", 13, 18)
    r.exits((15, 16, 17), 25)
    for i, x in enumerate((15, 16, 17)): r.event(f"North{i + 1}", x, 0, touch=True, solid=False)
    r.check((16, 24))
    return r, 1


def market():
    r = Street(22, "BigCityMarket", 56, 34)
    r.terrain("Earth", [(0, 0, 56, 34)])
    r.terrain("Cobbles", [(0, 14, 54, 5), (26, 0, 4, 34), (18, 19, 20, 9), (2, 28, 52, 2)])
    r.wall("iron wall", 0, 0, 26); r.wall("iron wall", 30, 0, 26)
    # upper row
    r.building("tenement", 1, 13, 2, "TenementWest"); r.building("inn", 6, 13, 3, "Inn"); r.building("tavern", 13, 13, 3, "Tavern")
    r.building("house moss", 19, 13, 2, "HouseMoss"); r.building("item shop", 34, 13, 3, "NakuriShop"); r.building("tenement brick", 40, 13, 2, "TenementEast")
    r.building("house slate", 45, 13, 2, "HouseSlate"); r.building("house clay", 50, 13, 1, "HouseClay")
    r.put("support pillar", 23, 8); r.put("support pillar", 30, 8)
    # lower row
    r.building("forge", 2, 27, 3, "Forge"); r.building("tenement", 8, 27, 2, "TenementSouth"); r.building("house clay", 13, 27, 1, "HouseSouth")
    r.building("house moss", 39, 27, 2, "HouseSouthEast"); r.building("tenement brick", 44, 27, 2, "TenementSouthEast"); r.building("house slate", 49, 27, 2, "HouseCorner")
    # under the plate, behind the houses
    for x in (6, 9, 12, 40, 43, 46): r.put("main pipe", x, 2, "Ground2")
    r.put("factory chimney", 32, 2, "Ground2"); r.put("factory chimney", 54, 8, "Ground2"); r.put("boiler", 54, 14); r.put("valve", 54, 17); r.put("boiler", 37, 4); r.put("steam vent", 18, 6); r.put("steam vent", 49, 5)
    r.scatter("barrel", (13, 5), (14, 5), (19, 7), (12, 13), (38, 13), (39, 13), (7, 27), (12, 27), (43, 27), (17, 26), (20, 5)); r.scatter("crate", (15, 5), (18, 13), (6, 26 + 1), (48, 27)); r.scatter("copper drum", (49, 13), (42, 4 + 1))
    # the square
    r.put("market stall red", 20, 20); r.put("market stall blue", 31, 20); r.put("market stall red", 35, 20); r.put("well", 21, 25); r.put("notice board", 33, 24)
    r.scatter("gas lamp", (25, 12), (30, 17), (25, 17), (11, 12), (39, 17), (25, 26), (30, 26), (48, 17), (4, 17))
    r.put("sacks", 23, 22); r.put("crate", 34, 22); r.put("dung cart", 44, 16)
    # south end
    r.terrain("Sludge", [(3, 31, 8, 3), (6, 30, 4, 4)], "Ground2"); r.put("scrap heap", 14, 31); r.put("iron fence", 20, 31); r.put("iron fence", 23, 31); r.put("iron fence", 30, 31); r.put("iron fence", 33, 31)
    r.put("scrap heap", 44, 31); r.put("coffee billboard", 37, 30); r.scatter("barrel", (50, 32), (51, 32), (12, 32))
    r.scatter("manhole", (14, 16), (41, 16), (28, 23), layer="Ground2"); r.scatter("cracks", (8, 15), (35, 17), (20, 28), (46, 29), layer="Ground2"); r.scatter("poop splats", (10, 17), (24, 15), (37, 16), (31, 28), (19, 24), layer="Ground2")
    r.scatter("loose stones", (4, 5), (41, 32), (52, 4), layer="Ground2")
    for i in range(4): r.event(f"North{i + 1}", 26 + i, 0, touch=True, solid=False)
    for i in range(5): r.event(f"West{i + 1}", 0, 14 + i, touch=True, solid=False)
    # the mess
    r.mess("heap", 27, 21, stays=True)
    for k, x, y in (("heap", 32, 16), ("heap", 6, 17), ("swirl", 18, 15), ("swirl", 40, 28), ("swirl", 23, 28), ("swirl", 50, 16), ("small", 12, 16), ("small", 36, 18), ("small", 46, 15),
                    ("small", 28, 10), ("small", 19, 24), ("small", 11, 29), ("small", 29, 31), ("small", 34, 27), ("swirl", 17, 4)): r.mess(k, x, y)
    # townsfolk (stand-in sprites)
    r.event("Complainer", 29, 19, sprite=("Actor5", 5)); r.event("StallRed", 21, 19, sprite=("Actor4", 1)); r.event("StallBlue", 32, 19, sprite=("Actor4", 2))
    r.event("CartPusher", 43, 17, sprite=("Actor5", 0), facing=6); r.event("TavernRegular", 18, 14, sprite=("Actor4", 6)); r.event("WellWatcher", 23, 26, sprite=("Actor5", 4), facing=4)
    r.event("Wanderer", 8, 29, sprite=("Actor5", 1), walk="RRLL"); r.event("WandererEast", 36, 23, sprite=("Actor4", 5), walk="DDDDUUUU")
    r.event("NoticeBoard", 34, 26)
    for i in range(3): r.event(f"StallRed{i + 1}", 20 + i, 22); r.event(f"StallBlue{i + 1}", 31 + i, 22)  # talk over the stall
    r.exits((26, 27, 28, 29), 33)
    r.check((27, 32))
    return r, 21


def shop():
    r = Street(23, "BigCityNakuri", 21, 19, [(4, 5, 13, 11), (10, 16, 1, 1)])
    r.cells("Floorboards", r.floor); r.walls("timber wall")
    r.put("goods shelf", 4, 4); r.put("goods shelf", 7, 4); r.put("bottle shelf", 11, 4); r.put("wardrobe", 15, 4)
    r.put("low counter", 8, 8); r.put("low counter", 11, 8); r.put("rug", 9, 10, "Ground2"); r.put("doormat", 10, 15, "Ground2")
    r.put("goods shelf", 4, 8); r.put("goods shelf", 4, 11); r.put("bookshelf", 14, 12)
    r.put("sword display", 15, 7)
    r.scatter("barrel", (4, 14), (4, 15), (5, 15), (16, 15)); r.scatter("crate", (15, 15), (16, 14)); r.put("sacks", 13, 15)
    r.event("Nakuri", 10, 7, sprite=("$Nakuri", 0)); r.event("SwordDisplay", 15, 9); r.event("SwordDisplay2", 16, 9)
    r.exits((10,), 16); r.check((10, 15))
    return r, 22


def inn():
    r = Street(24, "BigCityInn", 21, 17, [(3, 5, 15, 9), (10, 14, 1, 1)])
    r.cells("Floorboards", r.floor); r.walls("timber wall")
    r.put("fireplace", 3, 3); r.put("bookshelf", 6, 4); r.put("low counter", 9, 7); r.put("stove", 13, 4); r.put("goods shelf", 15, 4)
    r.put("rug", 9, 9, "Ground2"); r.put("doormat", 10, 13, "Ground2")
    r.put("round table", 5, 8); r.put("stool", 4, 9); r.put("stool", 7, 9); r.put("round table", 5, 11); r.put("stool", 7, 12)
    for y in (8, 11): r.put("bed", 15, y); r.put("bed", 17, y)
    r.scatter("barrel", (3, 13), (4, 13)); r.put("crate", 12, 5); r.put("sacks", 13, 13)
    r.event("Fidel", 10, 6, sprite=("$Fidel", 0)); r.event("Guest", 4, 12, sprite=("Actor5", 3), facing=6)
    r.exits((10,), 14); r.check((10, 13))
    return r, 22


def square():
    r = Street(25, "BigCitySquare", 44, 38)
    r.terrain("Earth", [(0, 0, 44, 38)])
    r.terrain("Cobbles", [(6, 13, 34, 14), (20, 27, 4, 11), (36, 0, 4, 14), (2, 35, 40, 2)])
    r.wall("iron wall", 0, 0, 36); r.wall("iron wall", 40, 0, 4)
    r.building("temple", 17, 12, 4, "Temple")
    r.building("tenement", 1, 12, 2, "TenementWest"); r.building("house slate", 6, 12, 2, "HouseWest"); r.building("tenement brick", 11, 12, 2, "TenementMid")
    r.building("house clay", 28, 12, 1, "HouseEast"); r.building("tenement", 32, 12, 2, "TenementEast")
    r.building("house moss", 2, 34, 2, "HouseSouthWest"); r.building("tenement brick", 7, 34, 2, "TenementSouthWest"); r.building("house clay", 13, 34, 1, "HouseSouth")
    r.building("house slate", 26, 34, 2, "HouseSouthMid"); r.building("tenement", 31, 34, 2, "TenementSouthEast"); r.building("house moss", 37, 34, 2, "HouseSouthEast")
    for x in (3, 6, 12, 24, 27, 30): r.put("main pipe", x, 2, "Ground2")
    r.put("support pillar", 41, 4); r.put("factory chimney", 41, 11, "Ground2"); r.put("factory chimney", 3, 17, "Ground2"); r.put("boiler", 1, 20); r.put("copper pipe upright", 0, 14)
    r.put("great cog", 41, 20); r.put("scrap heap", 40, 23); r.put("boiler", 40, 16); r.put("steam vent", 5, 24); r.put("steam vent", 27, 5)
    # the square, the fountain in the middle
    r.put("foul fountain", 20, 18); r.put("mayor statue", 12, 15); r.put("notice board", 34, 20); r.put("market stall blue", 9, 21); r.put("coffee billboard", 16, 27)
    r.scatter("pew", (16, 23), (25, 23)); r.scatter("gas lamp", (18, 15), (25, 15), (18, 24), (25, 24), (7, 14), (35, 23), (19, 32), (24, 32))
    r.put("dung cart", 13, 25); r.put("no poop sign", 24, 19)
    r.scatter("barrel", (5, 12), (10, 12), (27, 12), (6, 34), (12, 34), (35, 34), (36, 34), (15, 12)); r.scatter("crate", (16, 12), (30, 34), (12, 23), (41, 34), (0, 26)); r.scatter("copper drum", (11, 34), (43, 26), (42, 26)); r.put("sacks", 8, 23)
    r.terrain("Sludge", [(0, 27, 5, 2), (1, 28, 6, 2)], "Ground2")
    r.scatter("iron fence", (38, 28), (41, 28), layer="Upper")
    r.scatter("manhole", (17, 20), (30, 25), layer="Ground2"); r.scatter("cracks", (9, 18), (27, 20), (33, 35), (21, 30), layer="Ground2")
    r.scatter("poop splats", (15, 21), (23, 24), (29, 17), (38, 10), (10, 36), layer="Ground2"); r.scatter("loose stones", (15, 5), (40, 9), (42, 31), layer="Ground2")
    # the way to The Works, barred until the temple scene
    for i, x in enumerate((36, 38)):
        r.event(f"Barrier{i + 1}", x, 1, sprite=(BARRIER, 0), fixed=True, gone=WORKS_OPEN); r.event(f"Barrier{i + 1}Side", x + 1, 1, fixed=True, gone=WORKS_OPEN)
    for i in range(4): r.event(f"North{i + 1}", 36 + i, 0, touch=True, solid=False)
    for k, x, y in (("heap", 15, 17), ("heap", 31, 19), ("heap", 21, 28), ("heap", 37, 6), ("swirl", 26, 17), ("swirl", 10, 16), ("swirl", 34, 25), ("swirl", 18, 22), ("swirl", 6, 35), ("small", 22, 16),
                    ("small", 8, 25), ("small", 33, 18), ("small", 28, 36), ("small", 22, 25), ("small", 39, 11), ("small", 16, 36), ("small", 41, 26)): r.mess(k, x, y)
    r.event("Preacher", 23, 13, sprite=("Actor5", 5)); r.event("Pilgrim", 19, 16, sprite=("Actor4", 3), facing=8); r.event("DungCollector", 12, 26, sprite=("Actor5", 0), facing=6)
    r.event("Arguer1", 28, 21, sprite=("Actor4", 0), facing=6); r.event("Arguer2", 30, 21, sprite=("Actor4", 4), facing=4); r.event("Arguer3", 29, 22, sprite=("Actor5", 4), facing=8)
    r.event("StallKeeper", 10, 20, sprite=("Actor4", 5))
    for i in range(3): r.event(f"StallKeeper{i + 1}", 9 + i, 23)
    r.event("Child", 14, 20, sprite=("Actor4", 1), walk="RRRDLLLU"); r.event("WorksGuard", 35, 14, sprite=("Actor4", 6))
    r.event("Statue", 12, 18); r.event("Statue2", 13, 18); r.event("Fountain", 21, 21, later=(CLEARED, (FOUNTAIN, 0))); r.events[-1]["pages"][-1]["step_anime"] = True; r.event("Fountain2", 22, 21); r.event("NoticeBoard", 35, 22)
    r.exits((20, 21, 22, 23), 37)
    r.check((21, 36), opened="Barrier")
    return r, 22


def temple():
    r = Street(26, "BigCityTemple", 23, 26, [(3, 5, 17, 19), (11, 24, 1, 1)])
    r.cells("Flagstones", r.floor); r.walls("stone wall"); r.wall("stone wall", 3, 1, 17)
    for x in (5, 8, 13, 16): r.put("stained window", x, 1)
    r.put("altar", 10, 5)
    for y in range(8, 24): r.put("aisle carpet", 10, y, "Ground2")
    r.scatter("candelabra", (9, 6), (13, 6), (3, 22), (19, 22)); r.scatter("temple pillar", (8, 8), (14, 8), (8, 13), (14, 13), (8, 18), (14, 18))
    for y in (13, 15, 17, 19): r.put("pew", 4, y); r.put("pew", 16, y)
    r.put("cage lift", 17, 4); r.put("bookshelf", 3, 4)
    r.scatter("cracks", (6, 11), (15, 22), layer="Ground2"); r.scatter("poop splats", (6, 21), layer="Ground2")
    r.event("BGG", 11, 9, sprite=("$BGG", 0), facing=8, gone=WORKS_OPEN); r.event("Altar", 11, 7)
    r.event("Lift", 18, 7); r.event("Acolyte", 5, 10, sprite=("Actor4", 7)); r.event("Worshipper", 17, 18, sprite=("Actor5", 6), facing=8)
    r.exits((11,), 24); r.check((11, 23))
    return r, 25


def works():
    r = Street(27, "BigCityWorks", 36, 28)
    r.terrain("Earth", [(0, 0, 36, 28)])
    r.terrain("Iron deck", [(1, 12, 34, 4), (20, 5, 14, 20)])
    r.terrain("Cobbles", [(16, 9, 4, 19)])
    r.terrain("Shaft", [(25, 17, 6, 5)], "Ground2")
    r.wall("iron wall", 0, 0, 36)
    for x in (1, 4, 7, 10, 22, 25, 28, 31): r.put("main pipe", x, 2, "Ground2")
    r.building("power plant", 2, 11, 1, "PowerPlant")
    r.building("sewer mouth", 16, 8, 1, "SewerMouth")
    r.terrain("Sludge", [(12, 6, 4, 2), (10, 7, 5, 2)], "Ground2")
    r.put("support pillar", 20, 5)
    r.scatter("boiler", (24, 6), (27, 6), (30, 6)); r.scatter("copper pipe", (24, 5), (27, 5), (30, 5), layer="Ground2")
    r.put("gauge console", 25, 10); r.put("valve", 29, 11); r.put("valve", 31, 11)
    r.scatter("coal heap", (2, 18), (5, 19), (3, 21)); r.put("dung cart", 10, 18); r.put("great cog", 22, 18); r.put("great cog", 32, 17); r.put("scrap heap", 8, 23); r.put("scrap heap", 31, 25)
    r.put("factory chimney", 12, 20, "Ground2"); r.put("factory chimney", 0, 21, "Ground2"); r.put("steam vent", 23, 24); r.put("steam vent", 32, 15); r.put("steam vent", 9, 14)
    for x in range(24, 31, 3): r.put("iron fence", x, 22)
    r.scatter("gas lamp", (14, 10), (20, 14), (15, 22), (20, 22)); r.put("no poop sign", 15, 16)
    r.scatter("barrel", (11, 12), (12, 12), (33, 12), (33, 13), (6, 26), (14, 26)); r.scatter("crate", (21, 23), (21, 24), (33, 8), (13, 12)); r.scatter("copper drum", (22, 11), (23, 11), (7, 17)); r.put("sacks", 20, 25)
    r.scatter("grate", (18, 13), (28, 14), (6, 14), layer="Ground2"); r.scatter("poop splats", (17, 11), (18, 18), (22, 14), layer="Ground2"); r.scatter("cracks", (17, 21), layer="Ground2"); r.scatter("loose stones", (10, 26), (5, 25), layer="Ground2")
    for k, x, y in (("heap", 18, 10), ("heap", 8, 16), ("heap", 21, 16), ("swirl", 16, 15), ("swirl", 13, 17), ("swirl", 28, 13), ("small", 19, 20), ("small", 5, 13), ("small", 17, 24), ("small", 31, 14)): r.mess(k, x, y)
    r.event("Foreman", 14, 13, sprite=("Actor4", 4)); r.event("Stoker", 5, 17, sprite=("Actor5", 0), facing=2); r.event("Engineer", 27, 13, sprite=("Actor4", 6), facing=8); r.event("SewerGuard", 15, 9, sprite=("Actor4", 0), facing=6)
    r.event("GaugeConsole", 26, 12)
    r.exits((16, 17, 18, 19), 27)
    r.check((17, 26))
    return r, 25


def tin_row():
    r = Street(28, "BigCityTinRow", 44, 32)
    r.terrain("Earth", [(0, 0, 44, 32)])
    r.terrain("Cobbles", [(33, 14, 11, 5)])
    r.terrain("Sludge", [(9, 18, 15, 5), (12, 17, 8, 7)], "Ground2")
    r.terrain("Floorboards", [(15, 17, 2, 7)], "Ground2")      # planks over the sludge
    r.wall("iron wall", 0, 0, 44)
    for x in (1, 4, 13, 16, 26, 29, 40): r.put("main pipe", x, 2, "Ground2")
    r.building("tenement", 1, 12, 2, "TenementWest"); r.building("tin shack", 6, 12, 2, "ShackWest"); r.building("tin lean-to", 11, 12, 1, "LeanTo"); r.building("rust shack", 15, 12, 1, "ShackRust")
    r.building("tenement brick", 20, 12, 2, "TenementFlat"); r.building("tin shack", 25, 12, 2, "ShackMid"); r.building("tenement", 30, 12, 2, "TenementEast"); r.building("tin lean-to", 35, 12, 1, "LeanToEast"); r.building("rust shack", 39, 12, 1, "ShackEast")
    r.building("rust shack", 2, 28, 1, "ShackSouth"); r.building("tin lean-to", 7, 28, 1, "LeanToSouth"); r.building("tin shack", 24, 28, 2, "ShackSouthMid"); r.building("rust shack", 30, 28, 1, "ShackSouthRust"); r.building("tin shack", 37, 28, 2, "ShackCorner")
    r.scatter("support pillar", (0, 13), (36, 19)); r.put("factory chimney", 42, 20, "Ground2")
    r.put("washing line", 4, 15); r.put("washing line", 25, 20); r.put("washing line", 12, 26)
    r.put("fire drum", 28, 15); r.put("fire drum", 6, 19); r.scatter("old mattress", (19, 11), (34, 27), (29, 27)); r.put("market stall red", 32, 20)
    r.scatter("scrap heap", (17, 25), (20, 28), (0, 21), (39, 21), (10, 29)); r.put("dung cart", 3, 19)
    r.scatter("barrel", (5, 12), (10, 12), (14, 12), (24, 12), (38, 12), (11, 28), (28, 28), (41, 27), (30, 16)); r.scatter("crate", (29, 12), (34, 12), (10, 28), (36, 28), (31, 22), (1, 28)); r.scatter("copper drum", (23, 28), (35, 28)); r.scatter("sacks", (35, 22), (6, 29))
    r.put("copper pipe upright", 43, 7); r.put("steam vent", 27, 5); r.put("steam vent", 9, 5); r.put("no poop sign", 32, 15)
    r.scatter("gas lamp", (34, 11), (40, 17))
    r.scatter("loose stones", (8, 14), (22, 16), (29, 24), (13, 30), (11, 24), (22, 3), layer="Ground2"); r.scatter("poop splats", (26, 17), (36, 16), (21, 24), layer="Ground2"); r.scatter("cracks", (38, 15), layer="Ground2"); r.scatter("manhole", (35, 17), layer="Ground2")
    for k, x, y in (("heap", 10, 14), ("heap", 28, 24), ("heap", 38, 18), ("swirl", 3, 17), ("swirl", 22, 14), ("swirl", 11, 25), ("swirl", 34, 24), ("small", 31, 18), ("small", 18, 15), ("small", 8, 17), ("small", 24, 24), ("small", 15, 29), ("small", 39, 30)): r.mess(k, x, y)
    r.event("ScrapPicker", 19, 26, sprite=("Actor5", 0), facing=6); r.event("FireWarmer", 27, 16, sprite=("Actor5", 4), facing=6); r.event("FireWarmer2", 29, 16, sprite=("Actor5", 5), facing=4)
    r.event("Washer", 27, 22, sprite=("Actor4", 5)); r.event("BridgeSitter", 17, 16, sprite=("Actor4", 6)); r.event("StallKeeper", 33, 19, sprite=("Actor5", 1))
    for i in range(3): r.event(f"StallKeeper{i + 1}", 32 + i, 22)
    r.event("Runner", 4, 22, sprite=("Actor4", 1), walk="DDRRRUULLL"); r.event("Collector", 23, 18 - 1, sprite=("Actor4", 0))
    for i in range(5): r.event(f"East{i + 1}", 43, 14 + i, touch=True, solid=False)
    r.check((42, 16))
    return r, 22


def bar():
    r = Street(29, "BigCityBar", 19, 15, [(3, 5, 13, 8), (9, 13, 1, 1)])
    r.cells("Floorboards", r.floor); r.walls("timber wall")
    r.put("bottle shelf", 3, 4); r.put("bottle shelf", 6, 4); r.put("low counter", 3, 7); r.put("low counter", 6, 7); r.put("beer barrels", 9, 3); r.put("dartboard", 12, 3); r.put("fireplace", 13, 3)
    for x in (4, 6, 8): r.put("stool", x, 8)
    r.put("round table", 12, 7); r.put("stool", 11, 8); r.put("stool", 14, 8); r.put("round table", 4, 10); r.put("stool", 3, 11); r.put("stool", 6, 11); r.put("piano", 12, 11)
    r.put("doormat", 9, 12, "Ground2"); r.put("rug", 8, 9, "Ground2"); r.put("barrel", 3, 12)
    r.event("Barkeeper", 5, 6, sprite=("Actor4", 2)); r.event("Regular", 6, 8, sprite=("Actor4", 4), facing=8); r.event("CardPlayer", 11, 8, sprite=("Actor5", 5), facing=6); r.event("CardPlayer2", 14, 8, sprite=("Actor4", 0), facing=4)
    r.event("Pianist", 13, 10, sprite=("Actor5", 6), facing=2); r.event("Sleeper", 6, 11, sprite=("Actor5", 0), facing=4); r.event("Dartboard", 12, 4)
    r.exits((9,), 13); r.check((9, 12))
    return r, 22


def forge():
    r = Street(30, "BigCityForge", 17, 15, [(3, 5, 11, 8), (8, 13, 1, 1)])
    r.cells("Flagstones", r.floor); r.walls("brick wall")
    r.put("forge fire", 3, 2); r.put("bellows", 7, 5); r.put("weapon rack", 9, 3); r.scatter("big axe", (12, 3), (13, 3))
    r.put("anvil", 8, 8); r.put("quench trough", 4, 8); r.put("coal heap", 3, 11); r.put("weapon rack", 11, 7); r.scatter("big axe", (13, 10),)
    r.put("copper drum", 11, 12); r.put("crate", 13, 12); r.put("crate", 12, 12); r.put("barrel", 6, 12); r.put("doormat", 8, 12, "Ground2")
    r.scatter("cracks", (6, 10), (10, 10), layer="Ground2")
    r.event("Kolthor", 8, 7, sprite=("$Kolthor", 0)); r.event("Anvil", 8, 8); r.event("Axes", 13, 11); r.event("ForgeFire", 5, 5)
    r.exits((8,), 13); r.check((8, 12))
    return r, 22


def flat():
    r = Street(31, "BigCityFlat", 17, 15, [(3, 5, 11, 8), (8, 13, 1, 1)])
    r.cells("Floorboards", r.floor); r.walls("timber wall")
    r.put("stove", 3, 4); r.put("goods shelf", 5, 4); r.put("wardrobe", 9, 4); r.put("bed", 12, 5); r.put("bed", 13, 5); r.put("old mattress", 13, 8)
    r.put("round table", 5, 8); r.put("stool", 4, 9); r.put("stool", 7, 9); r.put("washing line", 9, 10); r.put("crate", 3, 12); r.put("barrel", 4, 12); r.put("sacks", 13, 12); r.put("doormat", 8, 12, "Ground2")
    r.scatter("cracks", (7, 7), (10, 9), layer="Ground2")
    r.event("Parent", 5, 6, sprite=("Actor4", 5)); r.event("Grandparent", 4, 9, sprite=("Actor5", 4), facing=6); r.event("Kid", 10, 8, sprite=("Actor4", 1), walk="RRLL")
    r.exits((8,), 13); r.check((8, 12))
    return r, 28


def topside():
    r = Street(32, "BigCityTopside", 44, 28)
    r.terrain("Open air", [(0, 0, 44, 28)])
    r.terrain("Pale paving", [(1, 7, 42, 5), (1, 12, 30, 12)])
    r.terrain("Floorboards", [(31, 19, 2, 2)])
    r.wall("iron wall", 1, 24, 30); r.wall("iron wall", 31, 12, 12)     # the plate, seen from the side
    for x in range(1, 31, 3): r.put("brass railing", x, 24)
    for x in range(31, 43, 3): r.put("brass railing", x, 12)
    r.building("villa blue", 1, 10, 2, "VillaWest"); r.building("villa rose", 6, 10, 2, "VillaRose"); r.building("town hall", 12, 10, 4, "TownHall")
    r.building("villa rose", 22, 10, 2, "VillaMid"); r.building("villa blue", 28, 10, 2, "VillaBlue"); r.building("villa rose", 35, 10, 2, "VillaEast")
    r.scatter("topiary", (11, 9), (21, 9), (27, 9), (33, 9), (34, 9), (40, 9), (13, 18), (18, 18), (41, 9))
    # the gardens
    r.terrain("Lawn", [(2, 13, 9, 5), (21, 13, 9, 8)], "Ground2")
    r.scatter("hedge", *[(x, 13) for x in (2, 3, 4, 8, 9, 10, 21, 22, 23, 27, 28, 29)], *[(21, y) for y in (14, 19, 20)], *[(29, y) for y in (14, 19, 20)], (2, 14), (10, 14), (2, 17), (10, 17))
    r.scatter("flower bed", (4, 15), (7, 15), (23, 15), (26, 15), (23, 18), (26, 18))
    r.put("clean fountain", 14, 13); r.put("mayor statue", 24, 19); r.scatter("pew", (4, 17), (12, 20), (17, 20))
    r.scatter("gas lamp", (12, 11), (19, 11), (12, 16), (19, 16), (8, 21), (22, 21), (30, 15))
    r.put("cage lift", 3, 19); r.put("telescope", 15, 22)
    r.put("airship", 32, 14)
    r.scatter("cloud", (36, 25), (2, 26), (20, 26), (2, 2), (39, 2), layer="Ground2"); r.scatter("small cloud", (32, 23), (41, 22), (12, 27), (9, 1), (24, 2), (33, 0), layer="Ground2")
    r.event("Lift", 4, 22); r.event("Telescope", 15, 23)
    r.event("HallGuard", 14, 11, sprite=("Actor4", 0)); r.event("HallGuard2", 18, 11, sprite=("Actor4", 4))
    r.event("Gardener", 25, 16, sprite=("Actor5", 0)); r.event("Noble", 9, 19, sprite=("Actor5", 7), facing=6); r.event("Noble2", 11, 19, sprite=("Actor4", 2), facing=4)
    r.event("Butler", 28, 12, sprite=("Actor5", 5)); r.event("Stroller", 14, 19, sprite=("Actor5", 6), walk="RRRLLL"); r.event("Captain", 30, 18, sprite=("Actor5", 2), facing=2)
    r.event("Airship", 33, 19); r.event("Airship2", 33, 20); r.event("Fountain", 15, 16); r.event("Fountain2", 16, 16); r.event("Statue", 24, 22); r.event("Statue2", 25, 22)
    r.check((4, 23))
    return r, 26


def office():
    r = Street(33, "BigCityOffice", 17, 13, [(3, 5, 11, 6), (8, 11, 1, 1)])
    r.cells("Floorboards", r.floor); r.walls("timber wall")
    r.put("trophy case", 3, 4); r.put("mayor portrait", 7, 3); r.put("tall clock", 10, 3); r.put("city map", 11, 3)
    r.put("rug", 7, 8, "Ground2"); r.put("mayor desk", 6, 6); r.put("doormat", 8, 10, "Ground2")
    r.put("bookshelf", 11, 7); r.put("couch", 3, 8); r.scatter("candelabra", (3, 6), (13, 5))
    r.event("Secretary", 10, 8, sprite=("Actor4", 5)); r.event("Desk", 7, 7); r.event("Desk2", 8, 7)
    r.event("Trophies", 4, 5); r.event("Portrait", 7, 4); r.event("CityMap", 12, 4)
    r.exits((8,), 11); r.check((8, 10))
    return r, 32


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    write(f"assets/graphics/Characters/{POOP}.png", poop_sheet())
    write(f"assets/graphics/Characters/{BARRIER}.png", barrier_sheet())
    write(f"assets/graphics/Characters/{FOUNTAIN}.png", fountain_sheet())
    save([(r, r.data([], parent)) for r, parent in (f() for f in (gate, market, shop, inn, square, temple, works, tin_row, bar, forge, flat, topside, office))], a.preview)


if __name__ == "__main__":
    main()
