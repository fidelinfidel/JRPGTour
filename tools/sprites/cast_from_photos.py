"""Six friends' walking sheets, with heads drawn from their photos.

Uses the same body, props and grids as cast_art.py; only the heads (and a few
clothes) differ. The photos themselves stay out of the project.

Usage (from the project root):
    python tools/sprites/cast_from_photos.py [--preview DIR]

Refuses to overwrite a sheet that was edited by hand (see guard.py).
"""
import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import cast_art as ca  # noqa: E402
import guard  # noqa: E402
import make_sprites as ms  # noqa: E402

FRAME = (70, 60, 68)    # thin metal glasses, lighter than the outline
GLASS = (206, 220, 234)

# Straight brown hair to the ears, a fringe swept across the forehead, thin glasses, clean-shaven.
CRACEN = {
    "palette": {"H": (70, 42, 32), "h": (112, 70, 48), "l": (150, 100, 68), "L": (186, 136, 94),
                "b": (96, 62, 46), "e": (84, 70, 60), "g": FRAME, "W": GLASS, "M": (190, 118, 100)},
    "body": ms.CHARACTERS["cracen"],
    "hoodie": True,
    "front": (7, 0, """
.....#########.....
...##hlllLLlhh##...
..#hllLLLLllllhh#..
.#hllLLLlllllhhhh#.
.#hlLLlllllhhhhhh#.
#hhlLllllhhlhhhhhh#
#hllLlllhhlhhhlhhh#
#hlllllhhlhhHllhhH#
#hllhlhHlhHSHlhhhH#
#hlhHhHSHHSSSHhlhH#
#hhHSbbbSSSbbbSHhH#
#hhHgggggSgggggHhH#
#hhHgWw#ggg#wWgHhH#
#HhHgWw#gSg#wWgHhH#
.#hHgggggsgggggHh#.
.#HhSSSSsssSSSShH#.
..#HsSSSSSSSSSsH#..
...#sSSSMMMSSSs#...
....#dsSSSSSsd#....
.....##ddddd##.....
"""),
    "left": (6, 0, """
.....#########......
...##hlllllhhh##....
..#hlLLLlllllhhh#...
.#hlLLLllllllhhhh#..
.#lLLlllhlllhhhhhh#.
#hLLllhhlllhhlhhhh#.
#hLllhhllhhhlhhhhhh#
#hllhHllhhlhhhlhhhH#
#hlhHhlhHlhhhlhhhhH#
#HhHSHhHlhhhlhhlhhH#
#HSbbbSHhlhhlhhlhhH#
.ggggggHhhlhhlhhhhH#
#S#wWgSHhhlhhlhhHH#.
#S#wWgSSHhhlhhhhHH#.
.gggggsSHhhlhhhHH#..
#sSSSSSSsHhhhhHH#...
.#SSSSSSsdHhhHH#....
.#MMSSSSsd#HH#......
..#sSSSssd##........
...#######..........
"""),
    "back": (7, 0, """
.....#########.....
...##hlllLLlhh##...
..#hllLLLLllllhh#..
.#hllLLLlllllhhhh#.
.#hlLLlllllhhhhhh#.
#hllllllllhhhhhhhh#
#hlllhlllhlhhhlhhh#
#hllhhllhhlhhhlhhh#
#hllhllhhlhhhlhhhH#
#hlhhllhhlhhhlhhhH#
#hlhhlhhhlhhhhlhhH#
#hhhhlhhhhhlhhhhhH#
#HhhlhhhHhhlhhHhhH#
#HhhlhhHhhhlhhHhHH#
.#HhhhHhhHhhhHhHH#.
.#HhHhHhhHhhHhHHH#.
..#HHhHHhHHhHHhH#..
...##HdHHdHHdH##...
"""),
}

# High bare forehead, short dark hair, half-rim glasses, full goatee and moustache, stubble, olive shirt.
_OLIVE = [(36, 34, 26), (72, 70, 48), (108, 106, 74), (142, 138, 100), (176, 170, 130)]
BGG = {
    "palette": {"H": (42, 30, 27), "h": (72, 53, 44), "l": (106, 82, 66), "b": (62, 44, 36), "B": (74, 48, 36),
                "t": (222, 180, 146), "M": (184, 112, 96), "g": FRAME, "W": GLASS, "e": (78, 66, 58)},
    "body": {**ca.BGG["body"], "shirt": _OLIVE, "torso_leather": _OLIVE[1:4]},
    "front": (8, 1, """
.....##.####.....
...##hhlhhlh##...
..#hhlhhlhhhhh#..
.#HhhlhhhlhhhhH#.
.#hHhHhHhHhHhHh#.
.#HHsHsHsHsHsHH#.
.#HsSSSSSSSSSsH#.
.#HSSSSSSSSSSSH#.
.#HSSSSSSSSSSSH#.
.#HbbbbSSSbbbbH#.
#dgggggSSSgggggd#
#dgWw#ggggg#wWgd#
#dgWw#gsSsg#wWgd#
.#SttSSsSsSSttS#.
.#SSSSBBBBBSSSS#.
.#StSBBMMMBBStS#.
.#tStBBBBBBBtSt#.
..#tStBBBBBtSt#..
...##sBBBBBs##...
"""),
    "left": (7, 1, """
....##.####.......
...#hhlhhlhh##....
..#hhlhhlhhhhh#...
.#hhlhhhlhhhhhh#..
.#hHhHhhhhlhhhh#..
.#HsHsHhhhhhhhhh#.
.#SSSSsHhhhhhhhH#.
.#SSSSSSHhhhhhhH#.
.#SSSSSSHhhhhhhH#.
.#bbbSSSHHhhhhHH#.
.ggggggSHHhhhhHH#.
#S#wWggggdsHhhH#..
#S#wWgSSHSsdHHH#..
#SttSSSSHssdHH#...
.#BBSSSSSdHHH#....
.#MMBStStsdH#.....
.#BBBtStssd#......
..#BBtsdd#........
...#####..........
"""),
    "back": (8, 1, """
.....##.####.....
...##hhlhhlh##...
..#hhlhhlhhhhh#..
.#HhhlhhhlhhhhH#.
.#hhhlhhhhlhhhh#.
.#hhlhhhlhhhhhH#.
.#hhhhhhhhhhhhH#.
.#HhhhHhhhhHhhH#.
.#HhHhhhhHhhhHH#.
.#HhhhhHhhhHhHH#.
#dHhhHhhhHhhhHHd#
#dHHhHhhHhhHhHHd#
#dHHhHHhHhHHhHHd#
.#HHHhHHhHHhHHH#.
..#HHHHHHHHHHH#..
..#HdHHdHHdHdH#..
...#dsssssssd#...
"""),
}

# Thick brown hair swept up and over, strong brows, a full face with faint stubble, charcoal tee.
_CHARCOAL = [(22, 22, 28), (46, 48, 56), (74, 76, 86), (102, 104, 114), (134, 136, 146)]
FIDEL = {
    "palette": {**ca.FIDEL["palette"], "H": (60, 44, 36), "h": (98, 74, 57), "l": (134, 105, 80), "L": (168, 138, 106),
                "b": (74, 54, 44), "t": (232, 188, 152), "e": (76, 66, 62), "M": (206, 122, 108)},
    "body": {**ms.CHARACTERS["fidel"], "shirt": _CHARCOAL, "torso_leather": _CHARCOAL[1:4]},
    "pizza": ca.FIDEL["pizza"],
    "front": (8, 1, """
....#########....
..##hllLLllhhh#..
.#hllLLLLlllhhh#.
.#hlLLLllllllhh#.
#hhlLLlllllhhhhh#
#hllLllhhhhHHhhh#
.#hllhHHsSSSsHh#.
.#hhHsSSSSSSSsH#.
.#HHSSSSSSSSSSH#.
.#HbbbbSSSbbbbH#.
#dSSSSSSSSSSSSSd#
#dSw##SSSSS##wSd#
#dSw#eSSsSSe#wSd#
.#SSSSSsssSSSSS#.
.#SSSSSSSSSSSSS#.
.#StSSSMMMSSStS#.
.#sStSStStSStSs#.
..#dsStStStSsd#..
...##dsssssd##...
"""),
    "left": (7, 1, """
....########......
..##hlLLlllhh##...
.#hlLLLllllhhhh#..
.#lLLllllllhhhh#..
#hLLllllhhlhhhhh#.
#hllhhhHhhhhhhhh#.
.#hHHsSsHhhhhhhH#.
.#SSSSSSHhhhhhhH#.
.#SSSSSSHHhhhhHH#.
.#bbbSSSSHhhhhHH#.
#SSSSSSSSHSsHhHH#.
#S##wSSSSHdSsHHH#.
#S#ewSSSSSdssHH#..
#sSSSSSSSSsdHH#...
.#SSSSSSSSSdHH#...
.#MMSStSSsdH#.....
.#sStStSSsd#......
..#dstssdd#.......
...#######........
"""),
    "back": (8, 1, """
....#########....
..##hllLLllhhh#..
.#hllLLLLlllhhh#.
.#hlLLLllllllhh#.
#hhllllllllhhhhh#
#hhlllhlllhhhhhh#
.#hllhhllhhhhhh#.
.#hhlhhhlhhhhhH#.
.#hhhhhhhhhhhhH#.
.#HhhHhhhhHhhHH#.
#dHhhHhhhHhhhHHd#
#dHHhHhhHhhHhHHd#
#dHHHhHHhHHhHHHd#
.#HHHHhHHHhHHHH#.
..#HHHHHHHHHHH#..
..#dHsHHsHHsHd#..
...#dsssssssd#...
"""),
}

# A round, full face, loose black curls falling onto the forehead, a short beard and moustache.
MISTERJRPG = {
    **ca.MISTERJRPG,
    "palette": {**ca.MISTERJRPG["palette"], "H": (28, 22, 25), "h": (54, 44, 47), "l": (90, 76, 78), "b": (40, 30, 30),
                "t": (208, 166, 136), "M": (186, 110, 98)},
    "front": (5, 1, """
......####.#####.......
....##hllhhhlllhh##....
...#hllhhHhllhhhhhh#...
..#hlhhhHhllhhHhhhhh#..
.#hhhHhhhlhhhhhHhhlhh#.
.#hlhhHhhhhHhhlhhHhhh#.
#hhlhHhhHhhHhhhHhhhlhh#
#hhhHhHhsHhsHhHshHhhhh#
#HhhhHsSHsSSSHsSsHhhhH#
.#hhHsSSSSSSSSSSSsHhh#.
.#hHHSbbbbSSSbbbbSHHh#.
.#HhHSSSSSSSSSSSSSHhH#.
..#HdSSw##SSS##wSSdH#..
..##dSSw#eSSSe#wSSd##..
...#sSSSSSsssSSSSSs#...
...#HSSSSHHHHHSSSSH#...
...#HtSSHMMMMMHSStH#...
...#HHtStHHHHHtStHH#...
....#HHtHHHHHHHtHH#....
.....##HHHHHHHHH##.....
"""),
    "left": (4, 1, """
......####.####........
....##hllhhhllhh##.....
..##hllhhHhllhhhhh##...
.#hlhhhHhhlhhhHhhhhh#..
.#hhHhhhhHhhlhhhhHhh#..
#hhhHhhlhhhHhhhlhhhhh#.
#HhsHhHhhlhhhHhhhlhhh#.
.#HsSHsHhhhHhhlhhhHhh#.
.#SSSSSsHhhhhHhhlhhhH#.
.#SSSSSSHhhHhhhhhHhhH#.
.#bbbbSSHHhhhhHhhhhH#..
.#SSSSSSSHdsHhhhHhhH#..
#SS##wSSSSdSsHhhhHH#...
#SS#ewSSSSdssHHHH#.....
#sSSSSSSSSSsdHH##......
.#HHHSSSSSSdHH#........
.#MMHStSSSdHH#.........
.#HHHHtStdHH#..........
..#HHHHtHHH#...........
...########............
"""),
    "back": (5, 1, ca.MISTERJRPG["back"][2]),
}

# Buzzed dark hair, a thick beard along the jaw. Fur and leather for the barbarian blacksmith.
KOLTHOR = {
    "palette": {"H": (40, 31, 29), "h": (66, 53, 48), "b": (52, 38, 33), "B": (50, 35, 30), "e": (74, 60, 52), "M": (184, 112, 98),
                "F": (232, 218, 190), "f": (178, 156, 122)},
    "body": {
        "hair": ms.BASES["Deformed.png"]["hair"],
        "shirt": [(46, 30, 22), (88, 58, 38), (126, 86, 54), (160, 116, 76), (194, 152, 106)],
        "torso_leather": [(60, 40, 30), (96, 66, 46), (134, 96, 64)],
        "pants": [(30, 32, 40), (62, 66, 80), (92, 98, 114), (124, 130, 146)],
        "shoes": [(52, 36, 28), (90, 62, 44), (128, 92, 62)],
    },
    "smith": True,
    "front": (8, 2, """
....#########....
..##hhhhhhhhh##..
.#HhhhhhhhhhhhH#.
.#HhhhhhhhhhhhH#.
.#HHhHhHHHhHhHH#.
.#HHsSSsHsSSsHH#.
.#HsSSSSSSSSSsH#.
.#HSSSSSSSSSSSH#.
.#HbbbbSSSbbbbH#.
#dHSSSSSSSSSSSHd#
#dHw##SSSSS##wHd#
#dHw#eSSsSSe#wHd#
.#HSSSSsssSSSSH#.
.#BSSSBBBBBSSSB#.
.#BBSBSMMMSBSBB#.
.#BBBBSBBBSBBBB#.
..#BBBBBBBBBBB#..
...##BBBBBBB##...
"""),
    "left": (7, 2, """
....########......
..##hhhhhhhh##....
.#hhhhhhhhhhhh#...
.#HhhhhhhhhhhhH#..
.#HsHhhhhhhhhhH#..
.#SSSsHhhhhhhhhH#.
.#SSSSSHhhhhhhHH#.
.#SSSSSHHhhhhHHH#.
.#bbbSSSHHhhhHHH#.
#SSSSSSSHdsHhHHH#.
#S##wSSSHdSsHHH#..
#S#ewSSSHdssHH#...
#sSSSSSSBBdHH#....
.#BBBSSBBBBB#.....
.#MMBSBBBBB#......
.#BBBBBBBBB#......
..#BBBBBBB#.......
...#######........
"""),
    "back": (8, 2, """
....#########....
..##hhhhhhhhh##..
.#HhhhhhhhhhhhH#.
.#HhhhhhhhhhhhH#.
.#HhhhhhhhhhhhH#.
.#HhhhhhhhhhhhH#.
.#HhhhhhhhhhhhH#.
.#HhhhhhhhhhhhH#.
.#HHhhhhhhhhhHH#.
#dHhhhhhhhhhhHHd#
#dHHhhhhhhhhhHHd#
#dHHHhhhhhhhHHHd#
.#HHHHHHHHHHHHH#.
..#sHHHHHHHHHs#..
..#dsssssssssd#..
...#dsssssssd#...
"""),
}
# Dark wavy hair swept up with a curl on the forehead, a slim face. Clothes as on his first sprite.
DEFORMED = {
    "palette": {"H": (44, 31, 27), "h": (78, 57, 47), "l": (116, 90, 73), "b": (60, 42, 36), "e": (80, 56, 46),
                "c": (246, 184, 154), "t": (214, 170, 142), "T": (250, 248, 244), "m": (112, 42, 46), "M": (206, 112, 104),
                "P": (246, 242, 234), "C": (150, 98, 60), "k": (214, 206, 196)},
    "body": {"hair": ms.BASES["Deformed.png"]["hair"], "shirt": ms.SHIRT, "torso_leather": ms.LEATHER,
             "pants": ms.PANTS, "shoes": ms.LEATHER},
    "front": (7, 0, """
......####.###.....
....##hllh#hllh##..
..##hlllhhhlllhhh#.
.#hhllhhhllhhhhhhh#
.#hlhhhHhhhlhhhhhh#
#hhhhHhhhHhhlhhHhh#
#hhlHhHhhhhHhhHhhH#
.#HhHsSHhhHsSsHhhH#
.#HhsSSSHhSSSSshH#.
..#HSSSSSHSSSSSH#..
..#HbbbSSSSSbbbH#..
..#HSSSSSSSSSSSH#..
.#dSw##SSSSS##wSd#.
.#dSw#eSSsSSe#wSd#.
..#ScSSSsssSSScS#..
..#SSSSSSSSSSSSS#..
..#SSSSSMMMSSSSS#..
...#sSSSSSSSSSs#...
....#dsSSSSSsd#....
.....##ddddd##.....
"""),
    "left": (5, 0, """
......####.####......
...###hllhhhllhh##...
.##hlllhhhlllhhhhh#..
#hllhhhllhhhhlhhhhh#.
#hhhhHhhhhlhhhhHhhh#.
#HhhHhhhHhhhhlhhhhhh#
.#HHshHhhhhHhhhhlhhh#
..#SsHsHhhhhhhHhhhhH#
..#SSSSSHhhlhhhhhhHH#
..#SSSSSSHhhhhlhhhH#.
..#bbbSSSHHhhhhhhHH#.
..#SSSSSSSHdsHhhhHH#.
.#SS##wSSSHdSsHhHH#..
.#SS#ewSSSSdssHHH#...
.#sSSSSScSSSsdHH#....
..#SSSSSSSSdHH#......
..#MMSSSSSsd#........
..#sSSSSSsd#.........
...#sSSSssd#.........
....#######..........
"""),
    "back": (7, 0, """
......####.###.....
....##hllh#hllh##..
..##hlllhhhlllhhh#.
.#hhllhhhllhhhhhhh#
.#hlhhhHhhhlhhhhhh#
#hhhhHhhhHhhlhhHhh#
#hhlHhHhhhhHhhHhhH#
#hhhhhhhhhHhhhlhhh#
#hlhhHhhhlhhhhhHhh#
#hhhhhhhHhhhhlhhhH#
.#hHhhhhhhhHhhhhH#.
.#HhhHhhhHhhhhHhH#.
.#HhhhhhHhhhHhhhH#.
.#dHhHhhhhhHhhhHd#.
..#HhhHhhHhhHhhH#..
..#HHhHHHhHHHhHH#..
...#dHHdHHHdHHd#...
....#dsssssssd#....
"""),
}
CUP = "..k..\n.###.\n#PPP#\n#CCC#\n#CCC#\n#PPP#\n.###."
FUR = {
    ms.DOWN: (9, 18, ".FFfFFfFFfFFfF.\nFfFFfFFfFFfFFfF\n.f.FfF.f.FfF.f."),
    ms.LEFT: (11, 17, ".FFfFFfFFf.\nFfFFfFFfFFf\n.f.FfF.f.F."),
    ms.UP: (9, 17, ".FFfFFfFFfFFfF.\nFfFFfFFfFFfFFfF\nfFfFFfFFfFFfFfF\n.f.FfF.f.FfF.f."),
}
# Iron forging hammer: a plain, blunt head (the ban hammer has a red stripe).
IRON = {"#": (22, 16, 20), "M": (150, 154, 168), "N": (108, 112, 128), "n": (68, 70, 86), "C": (150, 100, 58), "c": (96, 62, 38)}
HAMMER_FRONT = (22, 8, """
.#######..
#MMMMMNn#.
#MNNNNnn#.
#NNNNnnn#.
#Nnnnnnn#.
.#######..
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
..#Cc#....
..#Cc#....
..#Cc#....
..#Cc#....
...##.....
""")
HAMMER_LEFT = (20, 9, """
...#######
..#MMMMNn#
..#MNNNnn#
..#NNNnnn#
..#Nnnnnn#
...#######
....#Cc#..
....#Cc#..
...#Cc#...
...#Cc#...
..#Cc#....
..#Cc#....
.#Cc#.....
.#Cc#.....
""")

def free_hand(im, row, pal):
    """Take away the empty hand and sleeve end where a hand holding something will go."""
    down = row == ms.DOWN
    for x in range(22, ca.S) if down else range(0, 10):
        for y in range(22, 28):
            im.putpixel((x, y), (0, 0, 0, 0))
        if im.getpixel((x, 21))[3]:
            im.putpixel((x, 21), pal["#"] + (255,))
    for x in range(25, ca.S) if down else range(0, 7):
        for y in range(20, 22):
            im.putpixel((x, y), (0, 0, 0, 0))


def gear(im, row, col, pal, ch):
    """Drawn between the body and the head (called by cast_art.frame)."""
    dy = 0 if col == 1 else -1
    if ch.get("hoodie"):
        if row == ms.DOWN:
            ms.drawstrings(im, ch["body"])
        ms.draw_hood(im, row, ch["body"])
    if ch.get("coffee") and row == ms.DOWN:
        free_hand(im, row, pal)
        ca.stamp(im, (19, 19, CUP), pal, dy)
        ca.hand(im, 23, 21 + dy, pal)
    if ch.get("coffee") and row == ms.LEFT:
        ca.stamp(im, (5, 17, CUP), pal, dy)
        ca.hand(im, 9, 21 + dy, pal)
    if ch.get("smith"):
        ca.stamp(im, FUR[row], pal)
        if row == ms.LEFT:
            ca.stamp(im, HAMMER_LEFT, IRON, dy)
            ca.hand(im, 20, 20 + dy, pal)
            return
        free_hand(im, row, pal)
        x0, y0, t = HAMMER_FRONT
        if row == ms.UP:
            x0, t = 0, "\n".join(r.ljust(10, ".")[::-1] for r in t.strip("\n").split("\n"))
        ca.stamp(im, (x0, y0, t), IRON, dy)
        ca.hand(im, 24 if row == ms.DOWN else 4, 21 + dy, pal)


DEFORMED_COFFEE = {**DEFORMED, "coffee": True, "carrying": True, "gear": gear}
KOLTHOR["carrying"] = True
CRACEN["gear"] = KOLTHOR["gear"] = gear
SHEETS = {
    "$Cracen.png": (CRACEN, {}),
    "$BGG.png": (BGG, {}),
    "$Fidel.png": (FIDEL, {"apron": True}),
    "$Fidel_Pizza.png": (FIDEL, {"prop": "pizza"}),
    "$MisterJRPG.png": (MISTERJRPG, {}),
    "$Kolthor.png": (KOLTHOR, {}),
    "$Deformed.png": (DEFORMED, {}),
    "$Deformed_Coffee.png": (DEFORMED_COFFEE, {}),
}

if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    outs = [(n, os.path.join(ms.CHARS, n), ca.sheet(ch, o)) for n, (ch, o) in SHEETS.items()]
    for _, p, _ in outs:
        guard.check_writable(p)
    for _, p, sh in outs:
        sh.save(p)
        guard.record(p)
        print("wrote", p)
    if a.preview:
        ca.preview([sh for _, _, sh in outs], "photos", a.preview, beside=("$Axelrod.png", "$Miza_Waltz.png"))
