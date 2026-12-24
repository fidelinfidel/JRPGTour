"""Walking sheets for the human cast: hand-drawn heads on the shared body.

The body is the VX Ace generator body (as for $Cracen and $Axelrod),
recoloured. Heads and props are character grids, one character per pixel;
capital-to-dark letters are looked up in the character's own palette. The
right-facing row mirrors the left-facing one.

Usage (from the project root):
    python tools/sprites/cast_art.py fidel [--preview DIR]

Every sheet is 96x128 (down, left, right, up) and goes to
assets/graphics/Characters. Refuses to overwrite a sheet that was edited by
hand (see guard.py).
"""
import argparse
import os
import sys

from PIL import Image, ImageOps

sys.path.insert(0, os.path.dirname(__file__))
import guard  # noqa: E402
import make_sprites as ms  # noqa: E402

S = 32
SKIN = {(255, 217, 173): "S", (235, 179, 133): "s", (212, 140, 82): "d", (117, 62, 45): "D"}
COMMON = {
    "#": (22, 16, 20), "w": (246, 246, 250),
    # fair skin
    "S": (255, 217, 173), "s": (238, 186, 142), "d": (212, 146, 100), "D": (117, 62, 45),
}

# ---------------------------------------------------------------- Fidel
FIDEL = {
    "palette": {
        "H": (74, 48, 32), "h": (116, 80, 52), "l": (152, 110, 72), "L": (190, 148, 102),
        "b": (92, 62, 42), "e": (84, 58, 44), "t": (222, 174, 138), "M": (176, 104, 84),
        # pizza
        "o": (190, 120, 58), "Y": (250, 206, 96), "R": (200, 56, 44),
    },
    "body": ms.CHARACTERS["fidel"],
    "front": (8, 2, """
....#########....
...#hhlllllhh#...
..#hllLLLllllh#..
.#hllLLlllllhhh#.
.#hlLLllllhhhHh#.
.#hLllllhhhHHHH#.
.#hllhhhHHsSSsH#.
.#hhHHssSSSSSSH#.
.#HSSSSSSSSSSSH#.
.#HSbbbSSSbbbSH#.
#dSSSSSSSSSSSSSd#
#dSw##SSSSS##wSd#
#dSw##SSSSS##wSd#
.#Swe#SSsSS#ewS#.
.#stStSSSSStSts#.
.#dStStMMMtStSd#.
..#stststststs#..
...#dsssssssd#...
"""),
    "left": (7, 2, """
.....#######......
...##hhlllhh#.....
..#hllLLllllh#....
.#hlLLllllllhh#...
.#lLlllhlllhhhh#..
.#lllhhHhhhhhhH#..
.#hhHHsSHhhhhhH#..
.#HssSSSsHhhhhH#..
.#SSSSSSSHHhhHH#..
.#bbbSSSsHHhhHH#..
#SSSSSSSHdssHHH#..
#SS##wSSHdSsHHH#..
#SS##wSSSdssHH#...
#SS#ewSSSsdHHH#...
.#StSStSSsdHH.....
.#MMStStSsd##.....
..#tststsd#.......
...##dddd#........
"""),
    "back": (8, 2, """
....#########....
...#hhlllllhh#...
..#hllLLLllllh#..
.#hllLLlllllhhh#.
.#hllllllllhhhh#.
.#hlllllllllhhh#.
.#hllllllllhhhh#.
.#hhllllhlllhhh#.
.#HhhhhhhhhhhhH#.
#dHhHhhhhhHhhhHd#
#dHhhHhhhHhhhHHd#
#dHhHHhhHHhhHHHd#
.#HHHHHhHHHHHHH#.
..#HHHHHHHHHHH#..
...dHHdHHHdHHd...
...#dsssssssd#...
"""),
    # both hands under a pizza
    "pizza": {
        "front": (9, 20, """
...#########...
.##oYYRYYYRo##.
#oYYRYYYYRYYYo#
#oYYYYRYYYYRYo#
.#ooYYYYYYYoo#.
..###########..
"""),
        "left": (3, 21, """
..######.
#oYRYYRo#
#ooooooo#
.#######.
"""),
        "hands": {ms.DOWN: [(7, 23), (21, 23)], ms.LEFT: [(9, 23)]},
    },
}


# ---------------------------------------------------------------- BGG (his normal look)
_MAROON = [(44, 14, 22), (88, 26, 38), (134, 42, 52), (172, 66, 70), (206, 102, 98)]
BGG = {
    "palette": {
        "H": (38, 26, 22), "h": (70, 48, 38), "l": (106, 76, 58),
        "b": (56, 38, 30), "B": (64, 42, 32), "t": (218, 176, 146), "M": (178, 108, 92),
        "g": (40, 38, 48), "e": (74, 52, 40),
    },
    # clothes are a guess: maroon shirt, dark jeans, grey trainers
    "body": {
        "hair": ms.BASES["Deformed.png"]["hair"], "shirt": _MAROON, "torso_leather": _MAROON[1:4],
        "pants": [(22, 26, 44), (42, 52, 82), (62, 76, 112), (88, 104, 142)],
        "shoes": [(74, 74, 84), (128, 130, 142), (178, 180, 192)],
    },
    "front": (8, 2, """
....##.####.#....
..##hhllhhllh##..
..hhllhhllhhhhh..
.#hlhhllhhlhhhh#.
.#lhhlhhhlhhhhh#.
.#hHhhHhhhHhhhH#.
.#HsHhSHhHSsHhH#.
.#sSSHSSHSSSSsH#.
.#SbbbSSSSSbbbS#.
.#gggggSSSggggg#.
#dgwwegggggewwgd#
#dgwwegsSsgewwgd#
.#gggggsSsggggg#.
.#StSSBBBBBSStS#.
.#tStSBMMMBStSt#.
.#StStBBBBBtStS#.
..sStSsBBBsStSs..
..##dddBBBddd##..
"""),
    "left": (7, 2, """
......##.###......
....##hhlhhll#....
..##hhllhllhhh#...
.#hhllhhhlhhhhh#..
.#hlhhHhhhhlhhh#..
.#hHsHhHhhhhhhhh#.
.#HsSSHsHhhhhhhh#.
.#SSSSSSshhhhhhH#.
.#bbbSSSSHhhhhHH#.
.gggggSSSHhhhhHH#.
.gewwggggssdHhhH#.
#gewwgSsHSsdHHH#..
#gggggSSSssdHHH#..
.#BBBSStSdHHHH#...
.#MMBStStsdHH#....
.#BBBStStsd##.....
..#BBsssd#........
...######.........
"""),
    "back": (8, 2, """
....##.####.#....
..##hhllhhllh##..
..hhllhhllhhhhh..
.#hlhhllhhlhhhh#.
.#lhhlhhhlhhhhh#.
.#hhhlhhhhlhhhh#.
.#hlhhhhlhhhhhh#.
.#hhhhhhhhhhhhh#.
.#hhHhhhhHhhhhH#.
.#hhhhhHhhhhHhH#.
#dhhHhhhhHhhhHHd#
#dHhHhhHhhHhhHHd#
.#HHHhHHhHHhHHH#.
..HHHHHHHHHHHHH..
..#HdHHdHHdHdH#..
...#dsssssssd#...
"""),
}


# BGG before the reveal: a full robe, a deep hood and two lights for eyes. Nothing here
# hints at him (no glasses, beard or hair). Front and back are left halves, mirrored.
HOODED = {
    "palette": {
        "#": (16, 13, 26), "f": (8, 6, 14), "N": (96, 86, 134), "n": (64, 56, 94), "k": (40, 34, 62),
        "E": (226, 196, 255), "e": (150, 92, 236),
    },
    "robe": {
        "front": """
................
............####
..........##NNNN
.........#NNnnnn
........#Nnnnnkk
.......#Nnnnkkff
.......#Nnnkffff
.......#Nnkfffff
......#Nnnkfffff
......#Nnkffffff
......#Nnkffffff
......#NnkffEEff
......#Nnkffeeff
......#Nnnkfffff
......#nnnkfffff
......#knnnkffff
.......#knnnkfff
......##kknnnkkk
.....#Nn#kknnnnn
....#Nnnn#kkkkkk
....#Nnnnn#nnnkn
....#nnnnk#nnnkn
....#nnnkk#Nnnkn
....#knnkk#Nnnkn
....#kkkk##Nnnkn
.....####.#Nnnkn
.........#NnnnkN
.........#Nnnnkn
........#NnnnnkN
........#nnnknkn
........#knnkknk
.........#######
""",
        "back": """
................
............####
..........##NNNN
.........#NNnnnn
........#Nnnnnnn
.......#Nnnnnnnn
.......#Nnnnnnnn
.......#Nnnnnnnn
......#Nnnnnnnnn
......#Nnnnnnnnn
......#Nnnnnnnnk
......#Nnnnnnnnk
......#Nnnnnnnnk
......#Nnnnnnnkk
......#nnnnnnnkn
......#knnnnnnkn
.......#knnnnkkn
......##kkknnkkn
.....#Nn#kkkkkkk
....#Nnnn#kkkkkk
....#Nnnnn#nnnnn
....#nnnnk#nnnnk
....#nnnkk#Nnnnk
....#knnkk#Nnnnk
....#kkkk##Nnnnk
.....####.#Nnnnk
.........#Nnnnnk
.........#Nnnnnk
........#Nnnnnnk
........#nnnknnk
........#knnkknk
.........#######
""",
        "left": """
.
...........#######
.........##NNNNnnn##
........#NNnnnnnnnnk#
.......#Nnnnnnnnnnnnk#
.......#knnnnnnnnnnnkk#
.......#ffknnnnnnnnnnk#
.......#fffknnnnnnnnnkk#
.......#ffffknnnnnnnnnk##
.......#ffffknnnnnnnnnkk#
.......#ffffknnnnnnnnkk#
.......#EEffknnnnnnnnkk#
.......#eeffknnnnnnnnkk#
.......#ffffknnnnnnnkk#
.......#ffffknnnnnnkk#
........#ffknnnnnnkk#
........#kknnnnnnkk#
.........##kknnnkk#
..........#nnkkkknn#
.........#Nnn#NNnnk#
.........#Nn#NNnnnk#
.........#Nn#Nnnnk#k#
.........#Nn#nnnkk#k#
.........#Nnn#kkk#kk#
.........#Nnnn###nkk#
.........#Nnnnnknnkk#
........#Nnnnnnknnnkk#
........#Nnnnnnknnnkk#
........#Nnnnnkknnnkk#
.......#Nnnnnnknnnnkkk#
.......#knnnknkknnkkkk#
........##############
""",
    },
}


# ---------------------------------------------------------------- ManaDryad
# From the user's description: long white hair, purple robes, gold necklace, gold dot
# earrings, pale skin; the camera is hers in the design doc. Front and back are left halves.
MANADRYAD = {
    "palette": {
        "#": (34, 24, 48), "W": (252, 252, 255), "w": (216, 218, 236), "v": (166, 170, 204),
        "S": (255, 230, 208), "s": (242, 198, 172), "d": (214, 158, 134), "c": (250, 190, 176),
        "b": (176, 172, 196), "i": (246, 246, 250), "e": (120, 76, 150), "M": (206, 104, 112),
        "N": (172, 114, 218), "n": (126, 74, 176), "k": (82, 44, 126), "Y": (252, 208, 72),
        "C": (74, 74, 88), "L": (150, 212, 246),
    },
    "robe": {
        "front": """
................
...........#####
.........##WWWWW
........#WWWWWWw
.......#WWWwWWwW
......#WWWwWWwWW
......#WWwWWwWWw
......#WwWWwSSSS
......#WwWwSSSSS
......#WwWwSbbSS
......#WwwSSSSSS
......#WwwSi##SS
......#WwwSi#eSS
......#WwwcSSSSs
......#WWwYSSSMM
......#WWwwsSSSS
......#WWWw#dsss
......#WWWwNkYss
.....##WWWwNnkYY
....#N#WWWwNnnkY
....#Nn#WWwN##CC
....#Nnn#Ww#CCC#
....#nnnk##SCC#L
.....#nnnkkSCC#L
......####n#CCC#
.........#Nn####
.........#NnnkNn
........#NnnnkNn
........#NnnnkNn
.......#NnnnkNnn
.......#nkknkknk
........########
""",
        "back": """
................
...........#####
.........##WWWWW
........#WWWWWWw
.......#WWWwWWwW
......#WWWwWWwWW
......#WWwWWwWWw
......#WWwWWWwWW
......#WwWWWwWWW
......#WwWWWwWWw
......#WwWWwWWWw
......#WWwWWWwWW
......#WwWWWwWWW
......#WwWWWwWWw
......#WwWWwWWWw
......#WWwWWwWWw
......#WWwWWWwWW
......#WwWWWwWWw
.....##WwWWwWWWw
....#N#WwWWwWWWw
....#Nn#WwWWwWWw
....#Nnn#wWWwWWw
....#nnnk#wWwWWw
....#knnk#vwWwWv
.....####N#vwwWv
.........#N#vwwv
.........#NnN#vv
........#Nnnnk##
........#NnnnkNn
.......#NnnnkNnn
.......#nkknkknk
........########
""",
        "left": """
.
............######
..........##WWWWWW##
.........#WWWWwWWWWw#
........#WWWwWWwWWWWw#
.......#WWWwWWwWWWwWWw#
.......#WWwWWwWWWwWWWw#
.......#WwSSwWWWwWWWwww#
.......#wSSSwWWwWWWwWWw#
.......#SbbSSwWwWWWwWWw#
.......#SSSSSwWwWWwWWWw#
......#S##iSSwWwWWwWWWw#
......#S#eiSSwWWwWWwWWw#
......#sSSSSScwWWwWWwWw#
.......#MSSSSYwWWwWWwWw#
.......#SSSSSswWWwWWwWw#
........#sssdswWWwWWwWw#
.........###kYwWWwWWwWw#
..........#NYnwWWwWWwWv#
..........#NnNNnwWWwWWv#
.....####.#NNnnnkwWwWWv#
....#CCCC##NnnnnkwWwWv#
...#LL#CCSSNnnnkwwWwWv#
...#LL#CCSSnnnk#vWwWv#
....#CCC####kk#NvwWwv#
.....###..#NnnnNnvwwv#
..........#NnnnkNnvv#
.........#NnnnnkNnn#
.........#NnnnnkNnnn#
........#NnnnnkNnnnn#
........#nkknnkknnkkn#
.........############
""",
    },
}


def robed(ch, row, col):
    """A robe hides the feet, so it glides: the hem sways and the rest dips a pixel."""
    if row == ms.RIGHT:
        return ImageOps.mirror(robed(ch, ms.LEFT, col))
    view = {ms.DOWN: "front", ms.LEFT: "left", ms.UP: "back"}[row]
    pal = {**COMMON, **ch["palette"]}
    rows = ch["robe"][view].strip("\n").split("\n")
    rows = [r.ljust(S, ".") if row == ms.LEFT else r + r[::-1] for r in rows]
    assert len(rows) == S and all(len(r) == S for r in rows)
    if col != 1:
        sway = col - 1
        hem = ["".join(r[(x - sway) % S] for x in range(S)) for r in rows[26:]]
        rows = [rows[0]] + rows[:25] + hem
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c != ".":
                im.putpixel((x, y), pal[c] + (255,))
    return im


# ---------------------------------------------------------------- MisterJRPG
MISTERJRPG = {
    "palette": {
        "H": (22, 19, 26), "h": (48, 43, 56), "l": (88, 80, 102), "b": (30, 26, 34), "e": (72, 48, 36), "M": (178, 104, 92), "t": (206, 164, 134),
        "R": (200, 44, 48), "T": (236, 92, 80), "r": (134, 24, 40),            # cape
        "Y": (246, 204, 88), "y": (184, 132, 44), "C": (142, 94, 58), "c": (92, 58, 38),   # sword
    },
    # the outfit is a guess: cream hero's tunic, brown trousers and boots
    "body": {
        "hair": ms.BASES["Deformed.png"]["hair"],
        "shirt": [(56, 44, 40), (136, 116, 92), (194, 176, 142), (226, 212, 182), (248, 240, 218)],
        "torso_leather": [(92, 58, 38), (142, 94, 58), (184, 132, 84)],
        "pants": [(34, 26, 26), (74, 56, 50), (108, 84, 70), (142, 114, 94)],
        "shoes": [(58, 36, 26), (98, 62, 40), (134, 90, 58)],
    },
    "hero": True,
    "front": (5, 0, """
......####.####........
....##hllh##hllhh##....
..##hllhhHHhhllhhhh##..
.#hhlhhhHhhhhhllhhhhh#.
.#hlhhhHhhlhhhhhlhHhhh#
#hhhhHHhllhHhhlhhhhHhh#
#hlhHhhhlhHsHhhlhhHhlh#
#hhlhhHHhHsSsHhhHHhlhh#
.#HhhHsSHsSSSsHHSsHhhH#
#hhHHsSSSSSSSSSSSsHHhh#
#hlhHSSbbbSSSbbbSSHhlh#
.#HhHSSSSSSSSSSSSSHhH#.
..##dSSw##SSS##wSSd##..
...#dSSw##SSS##wSSd#...
....#SSwe#SsS#ewSS#....
....#SSSSSsssSSSSS#....
....#HSSHHHHHHHSSH#....
....#HtSHMMMMMHStH#....
....#HHtHHHHHHHtHH#....
.....#HHHHHHHHHHH#.....
......###########......
"""),
    "left": (4, 0, """
.....####.#####.##.....
...##hllhhhllhhhhh##...
.##hlhhHhhhhllhhhHhh##.
#hlhhhHhhlhhhhlhhhHhhh#
#hhhHHhhlhhhHhhlhhhhlh#
#hHHshHhhhhHhhhhlhHhhh#
.#HsSsHhlhhHhlhhhhHhlh#
..#SSSsHhlhhhhhHhhhlhh#
..#SSSSsHhhhlhhhHhhhhh#
..#SSSSSHhHhhlhhhhHhhH#
..#bbbSSSHHhhhlhhhhhH#.
..#SSSSSSSHdsHhhhHhhH#.
.#SS##wSSSSdSsHhhhHH#..
.#SS##wSSSHdssHHHH##...
.#sS#ewSSSHsdHH##......
..#SSSSSSSSHHH#........
..#HHHSSStHHH#.........
..#MMHStSHHH#..........
..#HHHHtHHH#...........
...#HHHHH##............
....#####..............
"""),
    "back": (5, 0, """
......####.####........
....##hllh##hllhh##....
..##hllhhHHhhllhhhh##..
.#hhlhhhHhhhhhllhhhhh#.
.#hlhhhHhhlhhhhhlhHhhh#
#hhhhHHhllhHhhlhhhhHhh#
#hlhHhhhlhhHhhlhhHhlhh#
#hhlhhHhhlhhHhhlhhhhlh#
#hhhlhhHhhhlhhHhhhlhhh#
#HhhhhHhhlhhhHhhlhhhhH#
#hHhhhhHhhhhHhhhhhHhhh#
.#hHhhhhHhhhhHhhhhHhH#.
.#HhHhhhhHhhhhHhhhHhH#.
..#HHhHhhHhhhHhhHhHH#..
..##HHHhHHhHhHHhHHH##..
....#dHHsHHsHHsHHd#....
....#HdsssssssssdH#....
.....#HdsssssssdH#.....
"""),
}
# The cape and the sword on his back, drawn between the body and the head.
HILT = """
...###
...#Y#
..#C#.
#Y#c#.
#YY#..
.#yY#.
..##..
"""
CAPE_BACK = (9, 17, """
..#TRRRRRRRT#..
.#TTRRRRRRRRr#.
.#TRRRRrRRRRr#.
.#TRRRRrRRRRr#.
.#TRRRRrRRRRr#.
.#TRRRRrRRRRr#.
.#TRRRRrRRRRr#.
.#TRRRRrRRRRr#.
#TTRRRRrRRRRRr#
#TRRRrrRRRrRRr#
#TRRRrrRRRrRRr#
#rrRrrrrRrrRrr#
.#############.
""")
CAPE_LEFT = (21, 18, """
RR#..
RRR#.
RRr#.
TRr#.
TRr#.
TRr#.
TRRr#
TRRr#
TRRr#
RRrr#
####.
""")


def hero_gear(im, row, col, pal):
    dy = 0 if col == 1 else -1                  # the hilt bounces with the step
    if row == ms.DOWN:
        for y in range(25, 31):                 # the cape shows behind his legs
            for x in range(8, 25):
                if not im.getpixel((x, y))[3]:
                    im.putpixel((x, y), pal["#" if x in (8, 24) or y == 30 else "r"] + (255,))
        for x in (7, 21):                       # and lies over both shoulders
            stamp(im, (x, 17, ".RRRR\nTRRRr\nRRRrr\n.rrr." if x == 7 else "RRRR.\nRRRRr\nTRRrr\n.rrr."), pal)
        stamp(im, (24, 12, HILT), pal, dy)
    elif row == ms.LEFT:
        stamp(im, CAPE_LEFT, pal)
        stamp(im, (22, 13, HILT), pal, dy)
    else:
        stamp(im, CAPE_BACK, pal)
        for t in range(13):                     # the scabbard, slung across the cape
            y = 17 + round(t * 0.8) + dy
            for i, c in enumerate("#cC#"):
                im.putpixel((9 + t, y + i), pal["Y" if t in (1, 12) and c != "#" else c] + (255,))
        stamp(im, (2, 12, "\n".join(r.ljust(6, ".")[::-1] for r in HILT.strip("\n").split("\n"))), pal, dy)


def stamp(im, part, pal, dy=0):
    x0, y0, text = part
    rows = text.strip("\n").split("\n")
    for y, r in enumerate(rows, y0 + dy):
        for x, c in enumerate(r, x0):
            if c != "." and 0 <= x < S and 0 <= y < S:
                im.putpixel((x, y), pal[c] + (255,))


def body(row, col, spec, pal, apron, carrying):
    """The recoloured generator body with its head removed."""
    name = "Deformed.png"
    base = Image.open(os.path.join(ms.CHARS, name)).convert("RGBA")
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    for y in range(17, S):
        # with both hands busy only the legs swing in the side view
        ox, oy = ms.frame_origin(0, row, 1 if carrying and row == ms.LEFT and y < 28 else col)
        for x in range(S):
            p = base.getpixel((ox + x, oy + y))
            if p[3]:
                im.putpixel((x, y), ms.recolour(p, y, spec, ms.BASES[name]) + (p[3],))
    if apron:
        ms.draw_apron(im, row, spec)
    for y in range(17, S):
        for x in range(S):
            p = im.getpixel((x, y))
            if p[3] and p[:3] in SKIN:
                im.putpixel((x, y), pal[SKIN[p[:3]]] + (255,))
    return im


def hand(im, x0, y0, pal):
    for y, r in enumerate(("#SS#", "#Ss#", "#sd#"), y0):
        for x, c in enumerate(r, x0):
            im.putpixel((x, y), pal[c] + (255,))


def frame(ch, row, col, apron=False, prop=None):
    if "robe" in ch:
        return robed(ch, row, col)
    if row == ms.RIGHT:
        return ImageOps.mirror(frame(ch, ms.LEFT, col, apron, prop))
    pal = {**COMMON, **ch["palette"]}
    im = body(row, col, ch["body"], pal, apron, prop or ch.get("carrying"))
    if prop and row == ms.DOWN:                 # the arms bend in to hold the prop
        for x in [*range(0, 10), *range(22, S)]:
            for y in range(17, 28):
                if y > 22 or not 8 <= x <= 23:
                    im.putpixel((x, y), (0, 0, 0, 0))
        for y in range(18, 23):
            for x in (8, 23):
                im.putpixel((x, y), pal["#"] + (255,))
            for x in (9, 22):
                im.putpixel((x, y), ch["body"]["shirt"][3 if y < 20 else 2] + (255,))
    view = {ms.DOWN: "front", ms.LEFT: "left", ms.UP: "back"}[row]
    if ch.get("hero"):
        hero_gear(im, row, col, pal)
    if "gear" in ch:
        ch["gear"](im, row, col, pal, ch)
    stamp(im, ch[view], pal)
    if prop and view in ch[prop]:
        dy = 0 if col == 1 else -1              # it bounces with the step
        stamp(im, ch[prop][view], pal, dy)
        for x, y in ch[prop]["hands"][row]:
            hand(im, x, y + dy, pal)
    return im


# output file: (character, options)
SHEETS = {
    "manadryad": {"$ManaDryad.png": (MANADRYAD, {})},
    "misterjrpg": {"$MisterJRPG.png": (MISTERJRPG, {})},
    "bgg": {"../../../art/sprites/previous/$BGG.png": (BGG, {}), "$BGG_Hooded.png": (HOODED, {})},
    "fidel": {
        "../../../art/sprites/previous/$Fidel.png": (FIDEL, {"apron": True}),
        "../../../art/sprites/previous/$Fidel_Pizza.png": (FIDEL, {"prop": "pizza"}),
    },
}


def sheet(ch, opts):
    out = Image.new("RGBA", (96, 128), (0, 0, 0, 0))
    for row in range(4):
        for col in range(3):
            out.paste(frame(ch, row, col, **opts), (col * S, row * S))
    return out


def preview(sheets, name, folder, beside=("$Cracen.png", "$Axelrod.png", "$BGG.png")):
    bg = (110, 146, 96, 255)
    c = Image.new("RGBA", (len(sheets) * 100 + 36, 128), bg)
    for i, sh in enumerate(sheets):
        c.alpha_composite(sh, (i * 100, 0))
    for i, n in enumerate(beside):
        c.alpha_composite(Image.open(os.path.join(ms.CHARS, n)).convert("RGBA").crop((32, 0, 64, 32)), (len(sheets) * 100 + 2, i * 34))
    c.resize((c.width * 6, c.height * 6), Image.NEAREST).save(os.path.join(folder, f"{name}_new_sheet.png"))
    frames = []
    for col in (0, 1, 2, 1):
        f = Image.new("RGBA", (160, 40 * len(sheets)), bg)
        for k, sh in enumerate(sheets):
            for row in range(4):
                f.alpha_composite(sh.crop((col * S, row * S, col * S + S, row * S + S)), (row * 40 + 4, k * 40 + 4))
        frames.append(f.resize((f.width * 6, f.height * 6), Image.NEAREST).convert("RGB"))
    frames[0].save(os.path.join(folder, f"{name}_new_walk.gif"), save_all=True, append_images=frames[1:], duration=180, loop=0)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("name", choices=sorted(SHEETS))
    ap.add_argument("--preview")
    a = ap.parse_args()
    outs = [(os.path.join(ms.CHARS, n), sheet(ch, o)) for n, (ch, o) in SHEETS[a.name].items()]
    for p, _ in outs:
        guard.check_writable(p)
    for p, sh in outs:
        sh.save(p)
        guard.record(p)
        print("wrote", p)
    if a.preview:
        preview([sh for _, sh in outs], a.name, a.preview)
