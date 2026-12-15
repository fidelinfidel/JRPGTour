"""One-time converter: RPG Maker VX Ace project -> Godot 4 project assets.

Usage:
    python -I tools/convert_rmvxa.py <rpgmaker_project_dir> <godot_project_dir> [--rtp <rtp_dir>]

Produces (inside the Godot project):
    assets/tilesets/*.png          normal tile sheets (A5, B-E), copied as-is
    assets/tilesets/baked/*.png    autotile sheets (A1-A4) pre-assembled: one row per
                                   autotile kind, one column per shape (+ animation frames)
    assets/tilesets/shadow.png     16 auto-shadow variants
    resources/tilesets/*.tres      Godot TileSets (custom data "rm_flags" = RPG Maker flags)
    scenes/maps/MapNNN.tscn        one scene per map with TileMapLayers
    data/maps/MapNNN.json          map metadata + events
    data/db/*.json                 database (actors, items, skills, system, ...); later rebuilt by hand
                                   as data/database/*.tres, so a re-run's data/db is only reference
    assets/graphics/**, assets/audio/**   referenced pictures/sounds (project + RTP)

Re-running overwrites generated files. It never writes to the RPG Maker project.
"""
import base64
import json
import os
import shutil
import struct
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rmarshal import RObj, load  # noqa: E402
from PIL import Image  # noqa: E402

TILE = 32
HALF = TILE // 2
DEFAULT_RTP = "C:/Program Files (x86)/Common Files/Enterbrain/RGSS3/RPGVXAce"

# --- Autotile tables (VX Ace layout; same as RPG Maker MV's Tilemap) ----------------
FLOOR_TABLE = [
    [[2,4],[1,4],[2,3],[1,3]],[[2,0],[1,4],[2,3],[1,3]],[[2,4],[3,0],[2,3],[1,3]],[[2,0],[3,0],[2,3],[1,3]],
    [[2,4],[1,4],[2,3],[3,1]],[[2,0],[1,4],[2,3],[3,1]],[[2,4],[3,0],[2,3],[3,1]],[[2,0],[3,0],[2,3],[3,1]],
    [[2,4],[1,4],[2,1],[1,3]],[[2,0],[1,4],[2,1],[1,3]],[[2,4],[3,0],[2,1],[1,3]],[[2,0],[3,0],[2,1],[1,3]],
    [[2,4],[1,4],[2,1],[3,1]],[[2,0],[1,4],[2,1],[3,1]],[[2,4],[3,0],[2,1],[3,1]],[[2,0],[3,0],[2,1],[3,1]],
    [[0,4],[1,4],[0,3],[1,3]],[[0,4],[3,0],[0,3],[1,3]],[[0,4],[1,4],[0,3],[3,1]],[[0,4],[3,0],[0,3],[3,1]],
    [[2,2],[1,2],[2,3],[1,3]],[[2,2],[1,2],[2,3],[3,1]],[[2,2],[1,2],[2,1],[1,3]],[[2,2],[1,2],[2,1],[3,1]],
    [[2,4],[3,4],[2,3],[3,3]],[[2,4],[3,4],[2,1],[3,3]],[[2,0],[3,4],[2,3],[3,3]],[[2,0],[3,4],[2,1],[3,3]],
    [[2,4],[1,4],[2,5],[1,5]],[[2,0],[1,4],[2,5],[1,5]],[[2,4],[3,0],[2,5],[1,5]],[[2,0],[3,0],[2,5],[1,5]],
    [[0,4],[3,4],[0,3],[3,3]],[[2,2],[1,2],[2,5],[1,5]],[[0,2],[1,2],[0,3],[1,3]],[[0,2],[1,2],[0,3],[3,1]],
    [[2,2],[3,2],[2,3],[3,3]],[[2,2],[3,2],[2,1],[3,3]],[[2,4],[3,4],[2,5],[3,5]],[[2,0],[3,4],[2,5],[3,5]],
    [[0,4],[1,4],[0,5],[1,5]],[[0,4],[3,0],[0,5],[1,5]],[[0,2],[3,2],[0,3],[3,3]],[[0,2],[1,2],[0,5],[1,5]],
    [[0,4],[3,4],[0,5],[3,5]],[[2,2],[3,2],[2,5],[3,5]],[[0,2],[3,2],[0,5],[3,5]],[[0,0],[1,0],[0,1],[1,1]],
]
WALL_TABLE = [
    [[2,2],[1,2],[2,1],[1,1]],[[0,2],[1,2],[0,1],[1,1]],[[2,0],[1,0],[2,1],[1,1]],[[0,0],[1,0],[0,1],[1,1]],
    [[2,2],[3,2],[2,1],[3,1]],[[0,2],[3,2],[0,1],[3,1]],[[2,0],[3,0],[2,1],[3,1]],[[0,0],[3,0],[0,1],[3,1]],
    [[2,2],[1,2],[2,3],[1,3]],[[0,2],[1,2],[0,3],[1,3]],[[2,0],[1,0],[2,3],[1,3]],[[0,0],[1,0],[0,3],[1,3]],
    [[2,2],[3,2],[2,3],[3,3]],[[0,2],[3,2],[0,3],[3,3]],[[2,0],[3,0],[2,3],[3,3]],[[0,0],[3,0],[0,3],[3,3]],
]
WATERFALL_TABLE = [
    [[2,0],[1,0],[2,1],[1,1]],[[0,0],[1,0],[0,1],[1,1]],[[2,0],[3,0],[2,1],[3,1]],[[0,0],[3,0],[0,1],[3,1]],
]

TILE_ID_A5, TILE_ID_A1, TILE_ID_A2, TILE_ID_A3, TILE_ID_A4, TILE_ID_MAX = 1536, 2048, 2816, 4352, 5888, 8192
# Per autotile sheet: (first global kind, kind count)
AUTO_SHEETS = {0: (0, 16), 1: (16, 32), 2: (48, 32), 3: (80, 48)}
A1_FRAMES = 4          # water animation frames baked per shape (pattern 0,1,2,1)
SHADOW_SOURCE = 9


def autotile_spec(kind, frame):
    """Return (setNumber, bx, by, table) for a global autotile kind (MV/Ace drawing logic)."""
    tx, ty = kind % 8, kind // 8
    table = FLOOR_TABLE
    if kind < 16:  # A1
        water = [0, 1, 2, 1][frame % 4]
        if kind == 0:
            bx, by = water * 2, 0
        elif kind == 1:
            bx, by = water * 2, 3
        elif kind == 2:
            bx, by = 6, 0
        elif kind == 3:
            bx, by = 6, 3
        else:
            bx = (tx // 4) * 8
            by = ty * 6 + (tx // 2) % 2 * 3
            if kind % 2 == 0:
                bx += water * 2
            else:
                bx += 6
                table = WATERFALL_TABLE
                by += frame % 3
        return 0, bx, by, table
    if kind < 48:  # A2
        return 1, tx * 2, (ty - 2) * 3, table
    if kind < 80:  # A3
        return 2, tx * 2, (ty - 6) * 2, WALL_TABLE
    # A4
    by = int((ty - 10) * 2.5 + (0.5 if ty % 2 == 1 else 0))
    return 3, tx * 2, by, (WALL_TABLE if ty % 2 == 1 else table)


def is_waterfall(kind):
    return 4 <= kind < 16 and kind % 2 == 1


def tile_location(tile_id):
    """Map an RPG Maker tile id to (source_id, atlas_x, atlas_y) in our generated TileSet."""
    if tile_id >= TILE_ID_A1:
        kind, shape = (tile_id - TILE_ID_A1) // 48, (tile_id - TILE_ID_A1) % 48
        for sheet, (first, count) in AUTO_SHEETS.items():
            if first <= kind < first + count:
                return sheet, shape, kind - first
    if tile_id >= TILE_ID_A5:
        t = tile_id - TILE_ID_A5
        return 4, t % 8, t // 8
    sheet = 5 + tile_id // 256
    t = tile_id % 256
    return sheet, (t // 128) * 8 + t % 8, (t % 128) // 8


# --- Ruby object -> JSON -----------------------------------------------------------------
def table_values(obj):
    d = obj.attrs["_data"]
    dim, xs, ys, zs, n = struct.unpack_from("<5i", d, 0)
    vals = list(struct.unpack_from("<%dh" % n, d, 20))
    return dim, xs, ys, zs, vals


def to_json(v):
    if isinstance(v, RObj):
        if v.cls == "Table":
            dim, xs, ys, zs, vals = table_values(v)
            return {"_class": "Table", "xsize": xs, "ysize": ys, "zsize": zs, "data": vals}
        if v.cls in ("Tone", "Color"):
            r, g, b, a = struct.unpack("<4d", v.attrs["_data"])
            return {"_class": v.cls, "r": r, "g": g, "b": b, "a": a}
        out = {"_class": v.cls}
        for k, val in v.attrs.items():
            out[k] = to_json(val)
        return out
    if isinstance(v, list):
        return [to_json(x) for x in v]
    if isinstance(v, dict):
        return {str(k): to_json(x) for k, x in v.items()}
    if isinstance(v, bytes):
        return v.decode("utf-8", "replace")
    return v


def collect_strings(v, out):
    if isinstance(v, str):
        out.add(v)
    elif isinstance(v, list):
        for x in v:
            collect_strings(x, out)
    elif isinstance(v, dict):
        for x in v.values():
            collect_strings(x, out)


class Converter:
    def __init__(self, src, dst, rtp):
        self.src, self.dst, self.rtp = src, dst, rtp
        self.data = os.path.join(src, "Data")
        self.strings = set()

    # -- helpers --
    def out(self, *parts):
        p = os.path.join(self.dst, *parts)
        os.makedirs(os.path.dirname(p), exist_ok=True)
        return p

    def find_graphic(self, folder, name):
        for root in (self.src, self.rtp):
            for ext in (".png", ".jpg"):
                p = os.path.join(root, "Graphics", folder, name + ext)
                if os.path.exists(p):
                    return p
        return None

    def write_json(self, rel, obj):
        with open(self.out(*rel.split("/")), "w", encoding="utf-8") as f:
            json.dump(obj, f, ensure_ascii=False, indent=1)

    # -- tilesets --
    def convert_tilesets(self, used_ids):
        tilesets = load(os.path.join(self.data, "Tilesets.rvdata2"))
        self.make_shadow_sheet()
        for ts in tilesets:
            if ts is None or ts.attrs["id"] not in used_ids:
                continue
            self.convert_tileset(ts, used_ids[ts.attrs["id"]])

    def make_shadow_sheet(self):
        img = Image.new("RGBA", (TILE * 16, TILE), (0, 0, 0, 0))
        shade = Image.new("RGBA", (HALF, HALF), (0, 0, 0, 128))
        for bits in range(16):
            for q in range(4):
                if bits & (1 << q):
                    img.paste(shade, (bits * TILE + (q % 2) * HALF, (q // 2) * HALF))
        img.save(self.out("assets", "tilesets", "shadow.png"))

    def bake_autotile_sheet(self, sheet, name, used_tiles):
        path = self.find_graphic("Tilesets", name)
        src = Image.open(path).convert("RGBA")
        first, count = AUTO_SHEETS[sheet]
        frames = A1_FRAMES if sheet == 0 else 1
        out = Image.new("RGBA", (TILE * 48 * frames, TILE * count), (0, 0, 0, 0))
        tiles = []  # (x, y, kind, shape_count, frame_count)
        for k in range(count):
            kind = first + k
            n_shapes = 48
            nframes = frames
            for f in range(frames):
                _, bx, by, table = autotile_spec(kind, f)
                if f == 0:
                    n_shapes = len(table)
                for s in range(n_shapes):
                    q = table[s]
                    for i in range(4):
                        sx = (bx * 2 + q[i][0]) * HALF
                        sy = (by * 2 + q[i][1]) * HALF
                        piece = src.crop((sx, sy, sx + HALF, sy + HALF))
                        out.paste(piece, ((s + 48 * f) * TILE + (i % 2) * HALF, k * TILE + (i // 2) * HALF))
            if sheet == 0:
                nframes = 3 if is_waterfall(kind) else 4
                if kind in (2, 3):  # deep sea/shallow decoration are not animated
                    nframes = 1
            row = out.crop((0, k * TILE, TILE * 48, (k + 1) * TILE))
            used = any((TILE_ID_A1 + kind * 48 + s) in used_tiles for s in range(n_shapes))
            if row.getbbox() is None and not used:
                continue
            tiles.append((k, kind, n_shapes, nframes))
        rel = "assets/tilesets/baked/%s.png" % name
        out.save(self.out(*rel.split("/")))
        return rel, tiles

    def convert_tileset(self, ts, used_tiles):
        tid, name, names = ts.attrs["id"], ts.attrs["name"], ts.attrs["tileset_names"]
        _, _, _, _, flags = table_values(ts.attrs["flags"])
        flags = [f & 0xFFFF for f in flags]
        ext, subs = [], []

        def add_ext(rel):
            ext.append(rel)
            return len(ext)

        def tile_lines(x, y, tile_id, frames=1):
            fl = flags[tile_id] if tile_id < len(flags) else 0
            lines = ["%d:%d/0 = 0" % (x, y)]
            if frames > 1:
                lines.insert(0, "%d:%d/animation_separation = Vector2i(47, 0)" % (x, y))
                lines.insert(1, "%d:%d/animation_frames_count = %d" % (x, y, frames))
                for f in range(frames):
                    lines.insert(2 + f, "%d:%d/animation_frame_%d/duration = 0.5" % (x, y, f))
            if fl & 0x10:
                lines.append("%d:%d/0/z_index = 2" % (x, y))
            lines.append("%d:%d/0/custom_data_0 = %d" % (x, y, fl))
            return lines

        for sheet in range(9):
            nm = names[sheet]
            if not nm:
                continue
            path = self.find_graphic("Tilesets", nm)
            if path is None:
                print("  WARNING: tileset image missing:", nm)
                continue
            lines = []
            if sheet in AUTO_SHEETS:
                rel, tiles = self.bake_autotile_sheet(sheet, nm, used_tiles)
                for row, kind, n_shapes, nframes in tiles:
                    for s in range(n_shapes):
                        lines += tile_lines(s, row, TILE_ID_A1 + kind * 48 + s, nframes)
            else:
                rel = "assets/tilesets/%s.png" % nm
                shutil.copyfile(path, self.out(*rel.split("/")))
                w, h = Image.open(path).size
                for y in range(h // TILE):
                    for x in range(w // TILE):
                        if sheet == 4:
                            tile_id = TILE_ID_A5 + y * 8 + x
                        else:
                            tile_id = (sheet - 5) * 256 + (x // 8) * 128 + y * 8 + x % 8
                            if tile_id % 256 == 0:
                                continue  # B/C/D/E tile 0 is always "empty"
                        lines += tile_lines(x, y, tile_id)
            subs.append((sheet, add_ext(rel), lines))

        shadow_ext = add_ext("assets/tilesets/shadow.png")
        subs.append((SHADOW_SOURCE, shadow_ext, ["%d:0/0 = 0" % b for b in range(16)]))

        res = ['[gd_resource type="TileSet" load_steps=%d format=3]' % (len(ext) + len(subs) + 1), ""]
        for i, rel in enumerate(ext, 1):
            res.append('[ext_resource type="Texture2D" path="res://%s" id="%d"]' % (rel, i))
        res.append("")
        for sheet, ext_id, lines in subs:
            res.append('[sub_resource type="TileSetAtlasSource" id="src_%d"]' % sheet)
            res.append('texture = ExtResource("%d")' % ext_id)
            res.append("texture_region_size = Vector2i(%d, %d)" % (TILE, TILE))
            res += lines
            res.append("")
        res.append("[resource]")
        res.append("tile_size = Vector2i(%d, %d)" % (TILE, TILE))
        res.append('custom_data_layer_0/name = "rm_flags"')
        res.append("custom_data_layer_0/type = 2")
        for sheet, _, _ in subs:
            res.append('sources/%d = SubResource("src_%d")' % (sheet, sheet))
        with open(self.out("resources", "tilesets", "tileset_%02d.tres" % tid), "w", encoding="utf-8") as f:
            f.write("\n".join(res) + "\n")
        print("  tileset %d %s: %d sources" % (tid, name, len(subs)))

    # -- maps --
    def load_maps(self):
        infos = load(os.path.join(self.data, "MapInfos.rvdata2"))
        maps = {}
        for mid in sorted(infos):
            maps[mid] = (infos[mid], load(os.path.join(self.data, "Map%03d.rvdata2" % mid)))
        return maps

    def convert_map(self, mid, info, m):
        _, w, h, zs, data = table_values(m.attrs["data"])

        def cell(x, y, z):
            return data[x + y * w + z * w * h] & 0xFFFF

        layers = {"Ground": [], "Ground2": [], "Shadows": [], "Upper": []}
        regions = [0] * (w * h)
        for y in range(h):
            for x in range(w):
                for z, lname in ((0, "Ground"), (1, "Ground2"), (2, "Upper")):
                    t = cell(x, y, z)
                    if t:
                        layers[lname].append((x, y) + tile_location(t))
                s = cell(x, y, 3)
                if s & 0x0F:
                    layers["Shadows"].append((x, y, SHADOW_SOURCE, s & 0x0F, 0))
                regions[y * w + x] = s >> 8

        def packed(cells):
            b = bytearray(struct.pack("<H", 0))
            for x, y, src, ax, ay in cells:
                b += struct.pack("<hhHHHH", x, y, src, ax, ay, 0)
            return base64.b64encode(bytes(b)).decode()

        name = info.attrs["name"]
        scn = [
            '[gd_scene load_steps=3 format=3]',
            "",
            '[ext_resource type="Script" path="res://scripts/map/GameMap.cs" id="1"]',
            '[ext_resource type="TileSet" path="res://resources/tilesets/tileset_%02d.tres" id="2"]' % m.attrs["tileset_id"],
            "",
            '[node name="Map%03d" type="Node2D"]' % mid,
            'script = ExtResource("1")',
            "MapId = %d" % mid,
            "",
        ]
        for i, lname in enumerate(["Ground", "Ground2", "Shadows", "Upper"]):
            scn += [
                '[node name="%s" type="TileMapLayer" parent="."]' % lname,
                'tile_map_data = PackedByteArray("%s")' % packed(layers[lname]),
                'tile_set = ExtResource("2")',
                "",
            ]
        scn += ['[node name="Characters" type="Node2D" parent="."]', "y_sort_enabled = true", ""]
        with open(self.out("scenes", "maps", "Map%03d.tscn" % mid), "w", encoding="utf-8") as f:
            f.write("\n".join(scn))

        events = []
        for eid in sorted(m.attrs["events"]):
            events.append(to_json(m.attrs["events"][eid]))
        meta = {k: to_json(v) for k, v in m.attrs.items() if k not in ("data", "events")}
        meta.update({"id": mid, "name": name, "parent_id": info.attrs["parent_id"], "regions": regions, "events": events})
        collect_strings(meta, self.strings)
        self.write_json("data/maps/Map%03d.json" % mid, meta)
        print("  map %d %-24s %dx%d  events=%d" % (mid, name, w, h, len(events)))

    # -- database --
    def convert_database(self):
        for nm in ["Actors", "Classes", "Skills", "Items", "Weapons", "Armors", "Enemies",
                   "Troops", "States", "Animations", "CommonEvents", "System"]:
            obj = to_json(load(os.path.join(self.data, nm + ".rvdata2")))
            collect_strings(obj, self.strings)
            self.write_json("data/db/%s.json" % nm, obj)
        infos = load(os.path.join(self.data, "MapInfos.rvdata2"))
        self.write_json("data/db/MapInfos.json", {str(k): to_json(v) for k, v in infos.items()})

    # -- referenced assets --
    def copy_image(self, path, folder):
        """Copy an image, fixing the extension when the content doesn't match it
        (RPG Maker accepts e.g. a PNG named .jpg; Godot does not)."""
        with open(path, "rb") as f:
            magic = f.read(8)
        stem, ext = os.path.splitext(os.path.basename(path))
        real = ".png" if magic.startswith(b"\x89PNG") else ".jpg" if magic.startswith(b"\xff\xd8") else ext
        if real != ext.lower():
            if os.path.exists(os.path.join(os.path.dirname(path), stem + real)):
                return 0  # a correctly named copy exists alongside; skip the mislabeled one
            print("  note: %s/%s%s is really %s, renamed" % (folder, stem, ext, real))
        shutil.copyfile(path, self.out("assets", "graphics", folder, stem + real))
        return 1

    def copy_assets(self):
        copied = 0
        graphic_dirs = ["Animations", "Battlebacks1", "Battlebacks2", "Battlers", "Characters", "Faces",
                        "Parallaxes", "Pictures", "Titles1", "Titles2"]
        for root in (self.rtp, self.src):  # project files override RTP files
            for folder in graphic_dirs:
                d = os.path.join(root, "Graphics", folder)
                if not os.path.isdir(d):
                    continue
                for fn in os.listdir(d):
                    stem = os.path.splitext(fn)[0]
                    if root == self.src or stem in self.strings:
                        copied += self.copy_image(os.path.join(d, fn), folder)
            d = os.path.join(root, "Graphics", "System")
            if os.path.isdir(d):
                for fn in os.listdir(d):
                    shutil.copyfile(os.path.join(d, fn), self.out("assets", "graphics", "System", fn))
                    copied += 1
            d = os.path.join(root, "Fonts")
            if os.path.isdir(d):
                for fn in os.listdir(d):
                    if fn.lower().endswith((".ttf", ".otf")):
                        shutil.copyfile(os.path.join(d, fn), self.out("assets", "fonts", fn))
                        copied += 1
            for folder in ["BGM", "BGS", "ME", "SE"]:
                d = os.path.join(root, "Audio", folder)
                if not os.path.isdir(d):
                    continue
                for fn in os.listdir(d):
                    if root == self.src or os.path.splitext(fn)[0] in self.strings:
                        shutil.copyfile(os.path.join(d, fn), self.out("assets", "audio", folder, fn))
                        copied += 1
        print("  copied %d asset files" % copied)

    def run(self):
        print("Database...")
        self.convert_database()
        print("Maps...")
        maps = self.load_maps()
        used = {}
        for mid, (info, m) in maps.items():
            self.convert_map(mid, info, m)
            _, w, h, zs, data = table_values(m.attrs["data"])
            used.setdefault(m.attrs["tileset_id"], set()).update(v & 0xFFFF for v in data[: w * h * 3])
        print("Tilesets...")
        self.convert_tilesets(used)
        print("Assets...")
        self.copy_assets()
        print("Done.")


def main():
    args = sys.argv[1:]
    rtp = DEFAULT_RTP
    if "--rtp" in args:
        i = args.index("--rtp")
        rtp = args[i + 1]
        del args[i:i + 2]
    if len(args) != 2:
        print(__doc__)
        sys.exit(1)
    sys.stdout.reconfigure(encoding="utf-8")
    Converter(args[0], args[1], rtp).run()


if __name__ == "__main__":
    main()
