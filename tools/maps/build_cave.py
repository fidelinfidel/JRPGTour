"""Builds the first four rooms of the dungeon 1 cave (maps 17-20) from the heist tileset, once.

    python tools/maps/build_cave.py [--preview DIR]

After this the maps belong to Godot's tile editor: a map saved there (or edited by hand) is never overwritten.
Region 1 marks tiles where random battles can happen. "dex_games" in a map's JSON lists the tour games fought in
that room; nothing reads either yet, they are there for the battle system.
"""
import argparse

from mapkit import Room as BaseRoom, load_area, save
import heist

AREA = load_area(heist)
TITLES = {17: "PersonaCaveEntrance", 18: "PersonaCavePalaceHall", 19: "PersonaCaveSideRoom", 20: "PersonaCaveThroneRoom"}


class Room(BaseRoom):
    def __init__(self, map_id, w, h, floor):
        super().__init__(AREA, map_id, TITLES[map_id], "persona_cave", w, h, floor)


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
    r.event("Quest64", 9, 6, sprite=("Monster2", 0), once=True, animate=True)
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
    r.event("Persona5", 10, 7, sprite=("Monster1", 0), once=True, animate=True)
    for i, x in enumerate((9, 10, 11, 12)): r.event(f"Exit{i + 1}", x, 20, touch=True, solid=False)
    r.check((10, 19))
    return r, [], 18


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    save([(r, r.data(games, parent)) for r, games, parent in (f() for f in (entrance, hall, side, throne))], a.preview)


if __name__ == "__main__":
    main()
