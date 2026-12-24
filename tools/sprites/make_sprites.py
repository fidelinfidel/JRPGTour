"""Generate character walking sheets by repainting the VX Ace generator body.

The custom sprites in the game (Nakuri, Deformed, Cracen's Mom, ProfOak) are
VX Ace character-generator output and share one body. This script takes one of
those sheets as a base, swaps its colour ramps (hair, shirt, trousers, shoes)
by colour and by position in the 32x32 frame, then paints extra details such
as glasses pixel by pixel.

Usage (from the project root):
    python tools/sprites/make_sprites.py cracen [--preview DIR]

Writes assets/graphics/Characters/$<Name>.png (96x128, 3 frames x 4 rows:
down, left, right, up). With --preview it also writes a 4x preview sheet and
an animated walk-cycle GIF into DIR.
"""
import argparse
import os
import sys

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CHARS = os.path.join(ROOT, "assets", "graphics", "Characters")
FRAME = 32
DOWN, LEFT, RIGHT, UP = range(4)

# --- Base bodies (VX Ace generator) -----------------------------------------
# Every generator sheet shares the shirt, trouser and leather ramps; the hair
# differs. Ramps run darkest to lightest.
SHIRT = [(40, 32, 56), (80, 64, 120), (128, 108, 179), (163, 151, 219), (199, 203, 255)]
# Leather browns: cuffs, collar laces and belt on the torso; shoes below.
LEATHER = [(120, 82, 61), (161, 120, 84), (194, 166, 120)]
PANTS = [(64, 59, 38), (130, 133, 110), (191, 176, 143), (227, 214, 191)]
BASES = {
    # Shaggy hair (grey-black).
    "Nakuri.png": {
        "hair": [(38, 41, 38), (59, 56, 56), (84, 89, 89), (133, 138, 140), (176, 184, 186)],
        # hair-tinted shadow where the fringe meets the forehead
        "hair_shadow": [(99, 72, 92), (157, 135, 156), (156, 100, 116)],
        "hair_rows": 32,
    },
    # Short swept hair (brown). Its ramp shares colours with the leather, so
    # hair is only recoloured down to the nape (row 18).
    "Deformed.png": {
        "hair": [(41, 31, 20), (69, 43, 43), (120, 82, 61), (161, 120, 84), (194, 166, 120)],
        "hair_shadow": [],
        "hair_rows": 19,
    },
}
EYE_WHITE = (211, 211, 211)
OUTLINE = (0, 0, 0)

# Row (inside a 32x32 frame) where the shoes start.
FEET_START = 29  # rows >= this are shoes


def ramp_map(src, dst):
    return {s: d for s, d in zip(src, dst)}


# --- Characters ---------------------------------------------------------------
CHARACTERS = {
    "cracen": {
        "out": "$Cracen_generator.png",  # replaced by cast_from_photos.py
        "base": ("Nakuri.png", 0),
        # Shaggy auburn-brown hair.
        "hair": [(48, 22, 14), (86, 40, 24), (128, 64, 36), (170, 98, 56), (208, 140, 88)],
        "hair_shadow": [(118, 66, 52), (190, 132, 104), (170, 104, 82)],
        # Twitch-purple hoodie.
        "shirt": [(30, 14, 58), (66, 32, 128), (104, 58, 196), (142, 98, 236), (186, 156, 255)],
        # Cuffs and belt become hoodie; the laces at the collar become drawstrings.
        "torso_leather": [(66, 32, 128), (104, 58, 196), (142, 98, 236)],
        "drawstring": (236, 236, 244),
        # Blue jeans.
        "pants": [(26, 36, 72), (52, 78, 136), (88, 122, 184), (140, 170, 220)],
        # White sneakers with grey shading.
        "shoes": [(120, 124, 136), (196, 198, 208), (236, 238, 244)],
        "glasses": (28, 24, 34),
        "hood": True,
    },
    "fidel": {
        "out": "$Fidel_generator.png",  # replaced by cast_art.py; its colours are still used there
        "base": ("Deformed.png", 0),
        # Short medium-brown hair swept to one side.
        "hair": [(44, 30, 20), (82, 56, 36), (124, 88, 58), (164, 124, 84), (198, 160, 114)],
        # Grey t-shirt; the leather cuffs and laces become more shirt.
        "shirt": [(26, 26, 32), (56, 58, 66), (90, 92, 102), (122, 124, 134), (156, 158, 168)],
        "torso_leather": [(56, 58, 66), (90, 92, 102), (122, 124, 134)],
        # Dark brown work trousers and brown shoes.
        "pants": [(30, 24, 22), (66, 54, 48), (104, 88, 78), (142, 124, 110)],
        "shoes": [(58, 38, 28), (92, 62, 42), (126, 90, 62)],
        # Innkeeper apron: edge, shadow, mid, light.
        "apron": [(96, 88, 80), (196, 190, 178), (232, 228, 218), (250, 249, 244)],
        "stubble": (232, 194, 160),
    },
}


def frame_origin(base_index, row, col):
    bx = (base_index % 4) * 96
    by = (base_index // 4) * 128
    return bx + col * FRAME, by + row * FRAME


def recolour(px, y, spec, base):
    """Return the new colour for base colour px at frame row y."""
    rgb = px[:3]
    if y < base["hair_rows"]:
        hair = ramp_map(base["hair"], spec["hair"])
        if rgb in hair:
            return hair[rgb]
        shadow = ramp_map(base["hair_shadow"], spec.get("hair_shadow", []))
        if rgb in shadow:
            return shadow[rgb]
    shirt = ramp_map(SHIRT, spec["shirt"])
    if rgb in shirt:
        return shirt[rgb]
    pants = ramp_map(PANTS, spec["pants"])
    if rgb in pants:
        return pants[rgb]
    if rgb in LEATHER:
        if y >= FEET_START:
            return spec["shoes"][LEATHER.index(rgb)]
        return spec["torso_leather"][LEATHER.index(rgb)]
    return rgb


def eye_boxes(frame):
    """Find each eye as a bounding box around the eye-white pixels."""
    pts = [(x, y) for y in range(FRAME) for x in range(FRAME)
           if frame.getpixel((x, y))[:3] == EYE_WHITE and frame.getpixel((x, y))[3]]
    if not pts:
        return []
    pts.sort()
    groups = []
    for p in pts:
        for g in groups:
            if any(abs(p[0] - q[0]) <= 2 and abs(p[1] - q[1]) <= 3 for q in g):
                g.append(p)
                break
        else:
            groups.append([p])
    boxes = []
    for g in groups:
        xs = [p[0] for p in g]
        ys = [p[1] for p in g]
        boxes.append((min(xs), min(ys), max(xs), max(ys)))
    return boxes


def draw_glasses(frame, row, colour, hair):
    """Thin dark rectangular frames around each eye, a bridge, and arms."""
    put = lambda x, y: 0 <= x < FRAME and 0 <= y < FRAME and frame.putpixel((x, y), colour + (255,))
    boxes = eye_boxes(frame)
    if not boxes:
        return
    # Each eye in the base is 4 rows tall: a black lid row, then white/iris rows.
    # The eye whites sit on the rows below the lid; the lens spans the eye.
    if row == DOWN:
        lenses = []
        for (x0, y0, x1, y1) in boxes:
            # The eye white is the outer column; the iris is the two inside it.
            ex0, ex1 = (x0, x0 + 2) if x0 < FRAME // 2 else (x0 - 2, x0)
            lenses.append((ex0, y0 - 1, ex1, y1 + 1))
        for (lx0, ly0, lx1, ly1) in lenses:
            # bottom bar and outer side; the black lid row reads as the top bar
            for x in range(lx0, lx1 + 1):
                put(x, ly1)
            side = lx0 - 1 if lx0 < FRAME // 2 else lx1 + 1
            for y in range(ly0, ly1 + 1):
                put(side, y)
        if len(lenses) == 2:
            a, b = sorted(lenses)
            for x in range(a[2] + 1, b[0]):
                put(x, a[1] + 1)
        return
    # Side views: one eye, a pupil column in front of a white column.
    x0, y0, x1, y1 = boxes[0]
    d = -1 if row == LEFT else 1          # direction the face points
    front = x0 + 2 * d                     # lens front edge, ahead of the pupil
    back = x0 - d                          # lens back edge, behind the white
    top, bottom = y0 - 1, y1 + 1
    for y in range(top, bottom + 1):
        put(front, y)
        put(back, y)
    for x in range(min(front, back), max(front, back) + 1):
        put(x, bottom)
    # arm from the lens back to the hair, along the lid row
    x = back - d
    for _ in range(5):
        if frame.getpixel((x, top))[:3] in hair:
            break
        put(x, top)
        x -= d


def drawstrings(frame, spec):
    """Turn the collar laces into two hoodie drawstrings (front view only)."""
    c = spec["drawstring"] + (255,)
    torso = spec["torso_leather"]
    for y in range(17, 24):
        for x in range(12, 21):
            if frame.getpixel((x, y))[:3] in torso and x in (14, 18):
                frame.putpixel((x, y), c)


def draw_hood(frame, row, spec):
    """A hood lying on the shoulders, seen from the back and the sides."""
    dark, mid, light, outline = spec["shirt"][1], spec["shirt"][2], spec["shirt"][3], spec["shirt"][0]
    if row == UP:
        # rows of (x_start, pattern); o=outline d=dark m=mid l=light
        shape = {
            17: (11, "ommllmmmmo"),
            18: (11, "odmlmmmmdo"),
            19: (12, "odmmmmdo"),
            20: (13, "oddddo"),
        }
    elif row == LEFT:
        shape = {17: (17, "mmo"), 18: (17, "dmmo"), 19: (18, "do")}
    elif row == RIGHT:
        shape = {17: (12, "omm"), 18: (11, "ommd"), 19: (12, "od")}
    else:
        return
    pal = {"o": outline, "d": dark, "m": mid, "l": light}
    for y, (x0, pat) in shape.items():
        for i, ch in enumerate(pat):
            frame.putpixel((x0 + i, y), pal[ch] + (255,))


SKIN = {(255, 217, 173), (235, 179, 133), (212, 140, 82), (117, 62, 45)}


def draw_apron(frame, row, spec):
    """A bib apron: bib, waist tie and skirt from the front, a panel and tie
    from the sides, and the bow from the back. Hands stay in front of it."""
    edge, shadow, mid, light = [c + (255,) for c in spec["apron"]]

    def put(x, y, c, over_skin=False):
        if 0 <= x < FRAME and 0 <= y < FRAME:
            if over_skin or frame.getpixel((x, y))[:3] not in SKIN:
                frame.putpixel((x, y), c)

    if row == DOWN:
        for y in (17, 18):                       # neck straps
            put(13, y, edge)
            put(18, y, edge)
        parts = [(19, 22, 13, 18), (24, 28, 11, 20)]   # bib, skirt
        for (y0, y1, x0, x1) in parts:
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1):
                    if x in (x0, x1) or y == y1:
                        c = edge
                    elif x == x1 - 1:
                        c = shadow
                    elif x == x0 + 1 or y == y0:
                        c = light
                    else:
                        c = mid
                    put(x, y, c)
        for x in range(11, 21):                  # waist tie
            put(x, 23, edge if x in (11, 20) else shadow)
        put(15, 26, shadow)                      # pocket seam
        put(16, 26, shadow)
        return
    if row in (LEFT, RIGHT):
        m = (lambda x: x) if row == LEFT else (lambda x: FRAME - 1 - x)
        for y in range(20, 29):                  # front panel, just inside the outline
            x = 0
            while x < FRAME and frame.getpixel((m(x), y))[3] == 0:
                x += 1
            for i, c in ((1, light if y == 20 else mid), (2, shadow)):
                put(m(x + i), y, edge if y == 28 else c)
        put(m(21), 22, light)                    # bow at the back
        put(m(21), 23, edge)
        put(m(21), 24, mid)
        return
    if row == UP:
        for x in range(11, 21):
            put(x, 23, shadow)
        bow = {22: (13, "lm..ml"), 23: (13, "lmeeml"), 24: (13, "ms..sm"), 25: (15, "ms")}
        pal = {"l": light, "m": mid, "s": shadow, "e": edge}
        for y, (x0, pat) in bow.items():
            for i, ch in enumerate(pat):
                if ch != ".":
                    put(x0 + i, y, pal[ch], over_skin=True)


def draw_stubble(frame, row, colour):
    """Light stubble: a sparse pattern on the lower face."""
    c = colour + (255,)
    if row == DOWN:
        pts = [(13, 16), (16, 16), (19, 16)]
    elif row == LEFT:
        pts = [(10, 16), (13, 16)]
    elif row == RIGHT:
        pts = [(FRAME - 1 - x, y) for x, y in [(10, 16), (13, 16)]]
    else:
        return
    for p in pts:
        if frame.getpixel(p)[:3] == (255, 217, 173):
            frame.putpixel(p, c)


def build(name):
    spec = CHARACTERS[name]
    base_file, base_index = spec["base"]
    base = Image.open(os.path.join(CHARS, base_file)).convert("RGBA")
    out = Image.new("RGBA", (96, 128), (0, 0, 0, 0))
    for row in range(4):
        for col in range(3):
            ox, oy = frame_origin(base_index, row, col)
            src = base.crop((ox, oy, ox + FRAME, oy + FRAME))
            fr = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))
            for y in range(FRAME):
                for x in range(FRAME):
                    p = src.getpixel((x, y))
                    if p[3] == 0:
                        continue
                    fr.putpixel((x, y), recolour(p, y, spec, BASES[base_file]) + (p[3],))
            if spec.get("glasses") and row != UP:
                draw_glasses(fr, row, spec["glasses"], spec["hair"])
            if spec.get("drawstring") and row == DOWN:
                drawstrings(fr, spec)
            if spec.get("hood"):
                draw_hood(fr, row, spec)
            if spec.get("apron"):
                draw_apron(fr, row, spec)
            if spec.get("stubble"):
                draw_stubble(fr, row, spec["stubble"])
            out.paste(fr, (col * FRAME, row * FRAME))
    path = os.path.join(CHARS, spec["out"])
    out.save(path)
    return out, path


def preview(sheet, name, outdir, scale=4):
    os.makedirs(outdir, exist_ok=True)
    bg = (106, 150, 92, 255)
    # Static sheet at 4x, beside the base body for comparison.
    spec = CHARACTERS[name]
    base_file, base_index = spec["base"]
    base = Image.open(os.path.join(CHARS, base_file)).convert("RGBA")
    bx, by = frame_origin(base_index, 0, 0)
    base = base.crop((bx, by, bx + 96, by + 128))
    canvas = Image.new("RGBA", (96 * 2 + 16, 128), bg)
    canvas.alpha_composite(sheet, (0, 0))
    canvas.alpha_composite(base, (96 + 16, 0))
    canvas = canvas.resize((canvas.width * scale, canvas.height * scale), Image.NEAREST)
    canvas.save(os.path.join(outdir, f"{name}_sheet.png"))
    # Walk cycle: frames 0,1,2,1 for each direction, side by side.
    frames = []
    for col in (0, 1, 2, 1):
        f = Image.new("RGBA", (4 * (FRAME + 8), FRAME), bg)
        for row in range(4):
            cell = sheet.crop((col * FRAME, row * FRAME, (col + 1) * FRAME, (row + 1) * FRAME))
            f.alpha_composite(cell, (row * (FRAME + 8) + 4, 0))
        frames.append(f.resize((f.width * scale, f.height * scale), Image.NEAREST).convert("RGB"))
    frames[0].save(os.path.join(outdir, f"{name}_walk.gif"), save_all=True,
                   append_images=frames[1:], duration=180, loop=0)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("name", choices=sorted(CHARACTERS))
    ap.add_argument("--preview")
    a = ap.parse_args()
    sheet, path = build(a.name)
    print("wrote", path)
    if a.preview:
        preview(sheet, a.name, a.preview)
        print("preview in", a.preview)


if __name__ == "__main__":
    sys.exit(main())
