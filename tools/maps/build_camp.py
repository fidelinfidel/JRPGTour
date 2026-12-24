"""Builds the party's camp (map 46), once, from the camp tileset.

    python tools/maps/build_camp.py [--preview DIR]

After this the map belongs to Godot's tile editor: a map saved there (or edited by hand) is never overwritten.
Everyone is an event shown only while they're in the party. Self switch A hides Deformed, MisterJRPG or ManaDryad for
one visit, and shows Axelrod for one (scripts/scene/Camp.cs sets it before the party arrives).
"""
import argparse
import copy

from mapkit import Room, load_area, save
import camp

AREA = load_area(camp)
CRONO, DEFORMED, MISTERJRPG, MANADRYAD = 2, 3, 4, 5      # their numbers in the party


def build():
    r = Room(AREA, 46, "Camp", "camp", 19, 15, [(2, 4, 15, 9), (8, 13, 3, 2)])
    r.terrain("Grass", [(0, 0, 19, 15)])
    r.terrain("Trodden dirt", [(3, 5, 13, 7), (8, 12, 3, 3)], "Ground2")
    r.put("fire glow", 7, 3)      # first, so the trees stand over its edge
    # the woods: a back row behind a front row, bushes closing the gaps
    for x in range(-1, 19, 2): r.put("tall pine", x, -1, "Ground2")
    for x in (0, 7, 9, 11, 13, 15, 17): r.put("tall pine" if x % 4 == 3 else "pine", x, 0 if x % 4 == 3 else 1)
    for x in range(2, 7): r.put("bush", x, 3, "Ground2")
    for y in range(4, 14):
        for x in (1, 17): r.put("bush" if (x + y) % 4 else "rocks", x, y, "Ground2")
    for x, y in ((0, 4), (0, 8), (17, 5), (17, 9)): r.put("pine", x, y)
    for x in list(range(2, 8)) + list(range(11, 17)): r.put("rocks" if x in (7, 13) else "bush", x, 13, "Ground2")
    for x in (0, 4, 12, 17): r.put("pine", x, 12)
    # the camp
    r.put("campfire", 9, 4); r.put("tent", 3, 2); r.put("backpack", 7, 5)
    r.put("worktop", 12, 5); r.put("firewood", 14, 4); r.put("barrel", 16, 5, "Upper"); r.put("crate", 2, 6)
    r.put("log seat", 9, 9); r.put("lantern", 7, 11); r.put("stump", 11, 8)
    r.put("cat bed", 7, 7)
    for n, x, y in (("grass tufts", 2, 8), ("wild flowers", 2, 11), ("grass tufts", 16, 8), ("wild flowers", 16, 10), ("pebbles", 10, 11), ("pebbles", 6, 9), ("wild flowers", 3, 12), ("grass tufts", 14, 12)):
        r.put(n, x, y)

    def only(actor, hidden=False):
        """The event just added needs actor in the party; hidden: and is gone for the visit while self switch A is on."""
        pages = r.events[-1]["pages"]
        pages[0]["condition"].update(actor_valid=True, actor_id=actor)
        if hidden:
            gone = copy.deepcopy(pages[0])
            gone["condition"].update(actor_valid=False, self_switch_valid=True)
            gone["graphic"]["character_name"] = ""
            gone.update(list=gone["list"][-1:], priority_type=0, through=True)
            pages.append(gone)

    for x in (8, 9, 10): r.event("Exit", x, 13, touch=True, solid=False)
    r.event("Arrival", 0, 0, solid=False); only(CRONO); r.events[-1]["pages"][0]["trigger"] = 3
    r.event("Crono", 7, 7, sprite=("$Crono", 0)); only(CRONO)
    r.event("Filly", 4, 8, sprite=("Animal", 1))
    r.event("FillyBowl", 5, 8, sprite=("$!Cat_Bowl", 0), scene=False)
    r.event("Fidel", 11, 6, sprite=("$Fidel", 0))
    r.event("Tent", 4, 5); r.event("Tent", 5, 5)
    r.event("Deformed", 14, 8, sprite=("$Deformed", 0)); only(DEFORMED, True)
    r.event("CoffeePot", 15, 8, sprite=("$!Camp_Coffee", 0), animate=True, fixed=True); only(DEFORMED)
    r.event("MisterJRPG", 12, 10, sprite=("$MisterJRPG", 0), facing=6); only(MISTERJRPG, True)
    r.event("Dummy", 13, 10, sprite=("$!Camp_Dummy", 0), fixed=True); only(MISTERJRPG)
    r.event("ManaDryad", 4, 10, sprite=("$ManaDryad", 0)); only(MANADRYAD, True)
    r.event("Weights", 5, 10, sprite=("$!Camp_Weights", 0), fixed=True); only(MANADRYAD)
    r.event("Axelrod", 7, 9, sprite=("$Axelrod", 0))
    here = r.events[-1]["pages"][0]
    away = copy.deepcopy(here)
    away["graphic"]["character_name"] = ""
    away.update(list=away["list"][-1:], priority_type=0, through=True)
    here["condition"].update(self_switch_valid=True)
    r.events[-1]["pages"] = [away, here]
    arrival = r.events.pop(3); r.check((9, 12)); r.events.insert(3, arrival)     # nobody walks to that one
    data = r.data([], 1)
    data.update(autoplay_bgs=True)
    data["bgs"].update(name="Fire", volume=45)
    return r, data


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    save([build()], ap.parse_args().preview)
