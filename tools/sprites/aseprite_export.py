"""Export a character .aseprite to the game's walking sheet PNG.

The .aseprite is the source: edit pixels there by hand, then run this. The
sheet is built from the tags down/left/right/up (3 frames each) by
aseprite_export.lua, so frame order and size in the file don't matter.
An exported PNG that was edited by hand is never overwritten (see guard.py).

Usage (from the project root):
    python tools/sprites/aseprite_export.py art/sprites/Cracen.aseprite \\
        --out "assets/graphics/Characters/$Cracen_v2.png" [--emote happy] [--preview DIR]
"""
import argparse
import json
import shutil
import os
import subprocess
import sys
import tempfile

sys.path.insert(0, os.path.dirname(__file__))
import guard  # noqa: E402

ASEPRITE = os.environ.get("ASEPRITE", "D:/Steam/steamapps/common/Aseprite/Aseprite.exe")
LUA = os.path.join(os.path.dirname(__file__), "aseprite_export.lua")
BG = (106, 150, 92, 255)


def export(src, out, emote=None):
    guard.check_writable(out)
    tmpdir = tempfile.mkdtemp(prefix="sprite_export_")
    sheet_tmp = os.path.join(tmpdir, "sheet.png")
    strip = os.path.join(tmpdir, "emote.png")
    cmd = [ASEPRITE, "-b", "--script-param", f"src={src}", "--script-param", f"out={sheet_tmp}"]
    if emote:
        cmd += ["--script-param", f"emote={emote}", "--script-param", f"emote_out={strip}"]
    subprocess.run(cmd + ["--script", LUA], check=True)
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    shutil.move(sheet_tmp, out)
    guard.record(out)
    return out, (strip if emote else None)


def preview(sheet_path, strip_path, outdir, name, compare=None, scale=4):
    """Side-by-side sheet at 4x, a walk GIF (all four directions) and an emote GIF."""
    from PIL import Image
    os.makedirs(outdir, exist_ok=True)
    sheet = Image.open(sheet_path).convert("RGBA")
    fw, fh = sheet.width // 3, sheet.height // 4
    panels = [sheet] + ([Image.open(compare).convert("RGBA")] if compare else [])
    width = sum(p.width for p in panels) + 16 * (len(panels) - 1)
    canvas = Image.new("RGBA", (width, max(p.height for p in panels)), BG)
    x = 0
    for p in reversed(panels):           # current sheet on the left, new on the right
        canvas.alpha_composite(p, (x, 0))
        x += p.width + 16
    canvas.resize((canvas.width * scale, canvas.height * scale), Image.NEAREST).save(
        os.path.join(outdir, f"{name}_compare.png"))
    frames = []
    for col in (0, 1, 2, 1):
        f = Image.new("RGBA", (4 * (fw + 8), fh), BG)
        for row in range(4):
            f.alpha_composite(sheet.crop((col * fw, row * fh, (col + 1) * fw, (row + 1) * fh)),
                              (row * (fw + 8) + 4, 0))
        frames.append(f.resize((f.width * scale, f.height * scale), Image.NEAREST).convert("RGB"))
    frames[0].save(os.path.join(outdir, f"{name}_walk.gif"), save_all=True,
                   append_images=frames[1:], duration=150, loop=0)
    if strip_path:
        meta = json.load(open(strip_path + ".json"))
        strip = Image.open(strip_path).convert("RGBA")
        ef = []
        for i in range(len(meta["durations"])):
            f = Image.new("RGBA", (meta["w"], meta["h"]), BG)
            f.alpha_composite(strip.crop((i * meta["w"], 0, (i + 1) * meta["w"], meta["h"])))
            ef.append(f.resize((meta["w"] * scale * 2, meta["h"] * scale * 2), Image.NEAREST).convert("RGB"))
        ef[0].save(os.path.join(outdir, f"{name}_emote.gif"), save_all=True, append_images=ef[1:],
                   duration=meta["durations"], loop=0)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("--out", required=True)
    ap.add_argument("--emote")
    ap.add_argument("--preview")
    ap.add_argument("--compare", help="current sheet to show beside the new one")
    a = ap.parse_args()
    out, strip = export(os.path.abspath(a.src), os.path.abspath(a.out), a.emote)
    print("wrote", out)
    if a.preview:
        name = os.path.splitext(os.path.basename(a.src))[0].lower()
        preview(out, strip, a.preview, name, a.compare)
        print("preview in", a.preview)


if __name__ == "__main__":
    main()
