"""Cracen, drawn from scratch as pixel art, split into Aseprite layers.

Each facing is a 32x32 character grid (one character per pixel, see PALETTE).
Walk frames and the emote are built from those grids, every pixel is put on
a layer (body, trousers, shoes, hoodie, hair, glasses), and the result is
written as JSON that tools/sprites/aseprite_build.lua turns into a layered,
indexed-colour .aseprite file with tagged animations.

Usage (from the project root):
    python tools/sprites/cracen_art.py            # build art/sprites/Cracen.aseprite
    python tools/sprites/cracen_art.py --png X    # quick preview PNG, no Aseprite

Once the .aseprite exists it is the source of truth: hand edits go there, and
this script refuses to overwrite it if it changed since it was generated (see
guard.py). Export the game sheet with tools/sprites/aseprite_export.py.
"""
import argparse
import json
import os
import subprocess
import sys

sys.path.insert(0, os.path.dirname(__file__))
import guard  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ASEPRITE = os.environ.get("ASEPRITE", "D:/Steam/steamapps/common/Aseprite/Aseprite.exe")
W = H = 32

# char: (layer, rgb). Index 0 in the palette is transparent ('.').
PALETTE = {
    "#": ("outline", (30, 20, 34)),
    # body
    "S": ("body", (255, 222, 186)),
    "s": ("body", (238, 184, 140)),
    "z": ("body", (204, 138, 104)),
    "e": ("body", (44, 30, 44)),
    "m": ("body", (196, 108, 100)),
    "k": ("body", (122, 42, 56)),
    "b": ("body", (248, 158, 150)),
    # trousers (jeans)
    "J": ("trousers", (140, 172, 222)),
    "j": ("trousers", (90, 124, 186)),
    "i": ("trousers", (54, 80, 140)),
    # shoes (white sneakers)
    "O": ("shoes", (242, 244, 250)),
    "o": ("shoes", (198, 200, 214)),
    "u": ("shoes", (118, 122, 140)),
    # hoodie (Twitch purple)
    "P": ("hoodie", (190, 160, 255)),
    "p": ("hoodie", (146, 100, 238)),
    "q": ("hoodie", (106, 60, 198)),
    "Q": ("hoodie", (66, 32, 128)),
    "W": ("hoodie", (240, 240, 248)),
    # hair (auburn brown)
    "Y": ("hair", (214, 146, 92)),
    "H": ("hair", (172, 98, 56)),
    "h": ("hair", (128, 62, 36)),
    "r": ("hair", (84, 38, 24)),
    # glasses
    "g": ("glasses", (78, 66, 92)),
    "l": ("glasses", (232, 242, 255)),
}
LAYERS = ["body", "trousers", "shoes", "hoodie", "hair", "glasses"]  # bottom to top

FRONT = [
    "................................",
    "...........##########...........",
    ".........##hHHYYYHHhh##.........",
    "........#hHHYYYYHHHhhhr#........",
    ".......#hHYYYHHYYHHHhhhr#.......",
    ".......#hHYYHHhYYHHhHhhr#.......",
    "......#hHHHHhhHYHHhhHhhrr#......",
    "......#hHHhhHHhhHHHhhHhhr#......",
    "......#hhsShhHHhhhHHhhhhr#......",
    "......#hhSSSSshhHhhhhHhhr#......",
    "......#hhggggggSSgggggghr#......",
    "......#hSgSeeSgSSgSeeSgsh#......",
    "......#hSgleeSgSSgleeSgsh#......",
    "......##SggggggSSggggggs##......",
    ".......#SSSSSSSSSSSSSSss#.......",
    "........#SSSSSSmmSSSSss#........",
    ".........#zSSSSSSSSSzz#.........",
    ".......#Qpppq#zzzz#qpppQ#.......",
    ".....#qPPPppppWqqWppppppqQ#.....",
    "....#PPp#pppppWqqWppppq#pqQ#....",
    "....#Ppq#pppppWqqWppppq#pqQ#....",
    "....#Ppq#ppppppqqppppqq#qqQ#....",
    "....#QQQ#ppQQQQQQQQQQpq#QQQ#....",
    "....#SSs#ppQppppppppQqq#SSs#....",
    "....#Ssz#qqQQQQQQQQQQqq#Ssz#....",
    ".....###QqqqqqqqqqqqqqqQ###.....",
    ".........##############.........",
    "..........#Jjji##jjji#..........",
    "..........#Jjji##jjji#..........",
    "..........#OOOo##OOOo#..........",
    "..........#ouuu##ouuu#..........",
    "...........####..####...........",
]

BACK = [
    "................................",
    "...........##########...........",
    ".........##hHHYYYHHhh##.........",
    "........#hHHYYYYHHHhhhr#........",
    ".......#hHYYYYHHHHHhhhhr#.......",
    ".......#hHHYYHHHHHhhhhrr#.......",
    "......#hHHHHHHhhhhhhhhhrr#......",
    "......#hhHHHHhhhhhhhhhhrr#......",
    "......#hhHHhhhHHhhhHHhhrr#......",
    "......#hhHhhhrHHhhrhHhhrr#......",
    "......#rhHhhrhHhhrhhHhhrr#......",
    "......#rhhhrhhHhhrhhhHhrr#......",
    "......#rrhrhhhhrhhhhrhhrr#......",
    "......##rhrhhrhhrhhrhhrr##......",
    ".......#rrhrrhrrhrrhrrrr#.......",
    "........#rrrrrrrrrrrrrr#........",
    ".........#r##rr##rr##r#.........",
    ".......#qpPPPPPPPPPPPPpq#.......",
    ".....#pqQpPPPPPPPPPPPPpQqp#.....",
    "....#PPp#QpPPPPPPPPPPpQ#pqQ#....",
    "....#Ppq#pQpPPPPPPPPpQp#pqQ#....",
    "....#Ppq#ppQpPPPPPPpQpp#qqQ#....",
    "....#QQQ#pppQpPPPPpQppp#QQQ#....",
    "....#SSs#ppppQQQQQQpppq#SSs#....",
    "....#Ssz#qqqqqqqqqqqqqq#Ssz#....",
    ".....###QqqqqqqqqqqqqqqQ###.....",
    ".........##############.........",
    "..........#Jjji##jjji#..........",
    "..........#Jjji##jjji#..........",
    "..........#oooo##oooo#..........",
    "..........#uuuu##uuuu#..........",
    "...........####..####...........",
]

# Facing left. Facing right is this mirrored.
SIDE = [
    "................................",
    "..........##########............",
    "........##hHHYYYHhhh##..........",
    ".......#hHYYYYHHHhhhhr#.........",
    "......#hHYYYHHYHHhhhhrr#........",
    ".....#hHYYHHhYHHHhhhhrr#........",
    ".....#hHHhhHHhHHhhHhhrr#........",
    "....#hhHhhhHHhhHHhhHhrr#........",
    "....#hhSShhhHhhhHhhHhhr#........",
    ".....#SSSSSshhHhhhHhhrr#........",
    ".....#ggggSSSShhhhhhhrr#........",
    ".....#geSggggSshhhhhhhr#........",
    ".....#leSgSSSzzhhhhhhhr#........",
    ".....#ggggSSSSzhhhhhhrr#........",
    "....#SSSSSSSSShhhhhr#...........",
    ".....#SmSSSSSSShhhr#............",
    "......#zSSSSSSzzhr#.............",
    ".......##zzzz#qppq#.............",
    "......#qPPPppppppppqQ#..........",
    "......#qWP#PPpq#ppqQ#...........",
    "......#qWP#Ppqq#ppqQ#...........",
    "......#qpp#Ppqq#pqqQ#...........",
    "......#qpp#QQQQ#pqqQ#...........",
    "......#qpp#SSSs#qqqQ#...........",
    "......#QQQ#Sssz#qqQQ#...........",
    "......#QqqQ####qqqqQ#...........",
    ".......##############...........",
    ".........#Jjjjji#...............",
    ".........#Jjjjji#...............",
    "........#OOOooo#................",
    "........#uuuuuu#................",
    ".........######.................",
]

# Side-view legs for the two step frames (rows 27-31 replace the standing legs).
SIDE_STEP_A = [
    ".........#Jjjjji#...............",
    "........#Jjj##jii#..............",
    ".......#OOoo#.#iii#.............",
    "......#uuuuu#..#uo#.............",
    ".......#####...###..............",
]
SIDE_STEP_B = [
    ".........#jjiJjj#...............",
    "........#iii##Jjj#..............",
    ".......#ooou#.#JJj#.............",
    "......#uuuuu#..#OO#.............",
    ".......#####...###..............",
]


def check(grid, name):
    assert len(grid) == H, f"{name}: {len(grid)} rows"
    for y, row in enumerate(grid):
        assert len(row) == W, f"{name} row {y}: {len(row)} wide"
        for c in row:
            assert c == "." or c in PALETTE, f"{name} row {y}: unknown {c!r}"


def g2l(grid):
    return [list(r) for r in grid]


def l2g(rows):
    return ["".join(r) for r in rows]


def lift_leg(grid, x0, x1):
    """Step pose for front/back views: one leg loses a row, so its foot lifts."""
    g = g2l(grid)
    for x in range(x0, x1 + 1):
        g[28][x], g[29][x], g[30][x], g[31][x] = g[29][x], g[30][x], g[31][x], "."
    return l2g(g)


def swing_hand(grid, x0, x1, dy):
    """Move one sleeve end and hand (rows 22-25) up or down a pixel."""
    g = g2l(grid)
    old = [row[:] for row in g]
    rows = range(22, 26)
    for y in rows:
        for x in range(x0, x1 + 1):
            g[y][x] = "."
    for y in rows:
        for x in range(x0, x1 + 1):
            ny = y + dy
            if old[y][x] != ".":
                g[ny][x] = old[y][x]
    if dy < 0:  # close the gap under the raised hand
        for x in range(x0 + 1, x1):
            g[25][x] = "#" if g[24][x] != "." else g[25][x]
    return l2g(g)


def side_step(legs, arm_dx):
    """Side-view step: new legs, and the arm (cols 10-15, rows 19-25) swung a pixel."""
    g = g2l(SIDE)
    for i, row in enumerate(legs):
        g[27 + i] = list(row)
    old = [row[:] for row in g]
    for y in range(19, 26):
        for x in range(10, 16):          # hoodie behind the arm
            g[y][x] = old[y][9] if x <= 12 else old[y][16]
        for x in range(10, 16):
            g[y][x + arm_dx] = old[y][x]
    return l2g(g)


def mirror(grid):
    return [row[::-1] for row in grid]


def happy_face(grid):
    """Eyes closed in happy arcs, open laughing mouth, blush."""
    g = g2l(grid)
    for ex in (10, 18):          # lens interiors: x ex..ex+3, rows 11-12
        for x in range(ex, ex + 4):
            g[11][x] = g[12][x] = "S"
        g[11][ex + 1] = g[11][ex + 2] = "e"
        g[12][ex] = g[12][ex + 3] = "e"
    g[14][9] = g[14][10] = "b"
    g[14][21] = g[14][22] = "b"
    g[15][14], g[15][15], g[15][16], g[15][17] = "k", "k", "k", "k"   # open "D" smile
    g[16][15], g[16][16] = "m", "m"
    return l2g(g)


def hop(grid):
    """The whole character one pixel higher."""
    return grid[1:] + ["." * W]


def frames():
    """[(tag, [(grid, ms), ...]), ...] in sheet order: down, left, right, up, then the emote."""
    walk = 150
    down = [lift_leg(swing_hand(FRONT, 21, 27, -1), 10, 15), FRONT,
            lift_leg(swing_hand(FRONT, 4, 10, -1), 16, 21)]
    left = [side_step(SIDE_STEP_A, -1), SIDE, side_step(SIDE_STEP_B, 1)]
    right = [mirror(f) for f in left]
    up = [lift_leg(swing_hand(BACK, 4, 10, -1), 10, 15), BACK,
          lift_leg(swing_hand(BACK, 21, 27, -1), 16, 21)]
    happy = happy_face(FRONT)
    emote = [(FRONT, 400), (happy, 160), (hop(happy), 120), (happy, 160), (hop(happy), 120), (happy, 500)]
    return [
        ("down", [(f, walk) for f in down]),
        ("left", [(f, walk) for f in left]),
        ("right", [(f, walk) for f in right]),
        ("up", [(f, walk) for f in up]),
        ("happy", emote),
    ]


def outline_layers(grid):
    """Give each outline pixel the layer of the nearest coloured pixel (top layer wins ties)."""
    owner = {}
    for y in range(H):
        for x in range(W):
            c = grid[y][x]
            if c != "." and c != "#":
                owner[(x, y)] = LAYERS.index(PALETTE[c][0])
    out = {}
    for y in range(H):
        for x in range(W):
            if grid[y][x] != "#":
                continue
            best = None
            for r in range(1, 6):
                cands = [owner[(x + dx, y + dy)] for dx in range(-r, r + 1) for dy in range(-r, r + 1)
                         if (x + dx, y + dy) in owner]
                if cands:
                    best = max(cands)
                    break
            out[(x, y)] = best if best is not None else 0
    return out


def build_json():
    chars = ["."] + list(PALETTE)
    palette = [[0, 0, 0]] + [list(PALETTE[c][1]) for c in PALETTE]
    index = {c: i for i, c in enumerate(chars)}
    data = {"w": W, "h": H, "palette": palette, "layers": LAYERS, "frames": [], "tags": []}
    n = 0
    for tag, frs in frames():
        start = n
        for grid, ms in frs:
            check(grid, tag)
            ol = outline_layers(grid)
            cels = {name: [0] * (W * H) for name in LAYERS}
            for y in range(H):
                for x in range(W):
                    c = grid[y][x]
                    if c == ".":
                        continue
                    layer = LAYERS[ol[(x, y)]] if c == "#" else PALETTE[c][0]
                    cels[layer][y * W + x] = index[c]
            data["frames"].append({"duration": ms, "cels": cels})
            n += 1
        data["tags"].append({"name": tag, "from": start + 1, "to": n,
                             "pingpong": tag != "happy"})
    return data


def preview_png(path, scale=4):
    from PIL import Image
    data = build_json()
    pal = [tuple(c) for c in data["palette"]]
    imgs = []
    for fr in data["frames"]:
        im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for name in LAYERS:
            for i, v in enumerate(fr["cels"][name]):
                if v:
                    im.putpixel((i % W, i // W), pal[v] + (255,))
        imgs.append(im)
    sheet = Image.new("RGBA", (W * 6, H * 5), (106, 150, 92, 255))
    k = 0
    for row, (tag, frs) in enumerate(frames()):
        for col in range(len(frs)):
            sheet.alpha_composite(imgs[k], (col * W, row * H))
            k += 1
    sheet.resize((sheet.width * scale, sheet.height * scale), Image.NEAREST).save(path)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--png", help="write a quick preview PNG instead of the .aseprite")
    ap.add_argument("--out", default=os.path.join(ROOT, "art", "sprites", "Cracen.aseprite"))
    a = ap.parse_args()
    if a.png:
        preview_png(a.png)
        print("wrote", a.png)
        return 0
    out = os.path.abspath(a.out)
    guard.check_writable(out)
    build_dir = os.path.join(os.path.dirname(__file__), "build")
    os.makedirs(build_dir, exist_ok=True)
    js = os.path.join(build_dir, os.path.basename(out) + ".json")
    with open(js, "w") as f:
        json.dump(build_json(), f)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    lua = os.path.join(os.path.dirname(__file__), "aseprite_build.lua")
    tmp = out + ".tmp.aseprite"
    subprocess.run([ASEPRITE, "-b", "--script-param", f"json={js}", "--script-param", f"out={tmp}",
                    "--script", lua], check=True)
    os.replace(tmp, out)
    guard.record(out)
    print("wrote", out)
    return 0


if __name__ == "__main__":
    sys.exit(main())
