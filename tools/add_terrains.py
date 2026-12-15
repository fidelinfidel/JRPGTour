"""
Adds Godot terrains to the converted tilesets, so autotiles connect when painting in Godot's TileMap editor.

The converter baked every RPG Maker autotile (A1-A4) into one row per tile kind, one column per shape. Each
shape is RPG Maker's answer to "which neighbours are the same kind?", and the shape tables say exactly which
quarter-pieces it was built from. This tool reads that back into Godot terrain peering bits:

    terrain set 0, "Match Corners and Sides": floors (the 47-tile blob; RPG Maker's 48th shape is a second
                   copy of the lone tile and gets no terrain, so painting never picks it)
    terrain set 1, "Match Sides":             walls, roofs and waterfalls (16 / 4 shapes)

One terrain per autotile kind, named after its sheet and place on it (e.g. "A2 #05" = 6th tile on A2).
Nothing else in the tilesets changes. Safe to run again: old terrain lines are replaced.

Usage (from the project folder):  python tools/add_terrains.py
Check:                            python tools/add_terrains.py --check <rpgmaker_project_dir>
                                  (compares against the original maps; only reads them)
"""
import colorsys
import glob
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from convert_rmvxa import (AUTO_SHEETS, FLOOR_TABLE, WALL_TABLE, WATERFALL_TABLE, TILE_ID_A1,  # noqa: E402
                           autotile_spec, table_values)
from rmarshal import load  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FLOOR_SET, SIDES_SET = 0, 1

# Godot's peering bit names, and which RPG Maker neighbour each one is (dx, dy).
SIDES = {"left_side": (-1, 0), "top_side": (0, -1), "right_side": (1, 0), "bottom_side": (0, 1)}
CORNERS = {"top_left_corner": (-1, -1), "top_right_corner": (1, -1),
           "bottom_left_corner": (-1, 1), "bottom_right_corner": (1, 1)}


def connections(table, shape):
    """Which of the 8 neighbours this RPG Maker shape treats as the same kind, from the quarter-pieces it
    is built of. Returns {(dx, dy): bool}; a corner is only True when both its sides are too."""
    quarters = table[shape]  # top-left, top-right, bottom-left, bottom-right; each [x, y] in half-tiles
    floor = table is FLOOR_TABLE
    waterfall = table is WATERFALL_TABLE
    conn = {}
    for i, (sx, sy) in enumerate(quarters):
        hx = -1 if i % 2 == 0 else 1      # the side this quarter touches horizontally
        vy = -1 if i < 2 else 1           # ... and vertically
        if waterfall:
            h_open = sx == (0 if hx < 0 else 3)
            v_open, diag = False, True
        elif floor and sy < 2:
            # Top of an A1/A2 block: the right half holds inner corners (both sides joined, diagonal not);
            # the left half is the lone-tile preview (nothing joined).
            h_open = v_open = sx < 2
            diag = False
        else:
            top = 2 if floor else 0
            bottom = 5 if floor else 3
            h_open = sx == (0 if hx < 0 else 3)
            v_open = sy == (top if vy < 0 else bottom)
            diag = not h_open and not v_open
        for key, value in (((hx, 0), not h_open), ((0, vy), not v_open), ((hx, vy), diag)):
            if conn.get(key, value) != value:
                raise ValueError(f"shape {shape}: quarters disagree about neighbour {key}")
            conn[key] = value
    for (dx, dy) in list(conn):
        if dx and dy:
            conn[(dx, dy)] = conn[(dx, dy)] and conn[(dx, 0)] and conn[(0, dy)]
    return conn


def peering_bits(table, shape):
    conn = connections(table, shape)
    bits = [name for name, d in SIDES.items() if conn[d]]
    if table is FLOOR_TABLE:
        bits += [name for name, d in CORNERS.items() if conn[d]]
    return bits


def kind_table(kind):
    return autotile_spec(kind, 0)[3]


def terrain_lines_for(path):
    """New contents of one tileset .tres with terrains added."""
    with open(path, encoding="utf-8") as f:
        lines = [l for l in f.read().split("\n") if "/terrain" not in l and not l.startswith("terrain_set_")]

    # Which autotile rows each source has (atlas y = kind - first kind of that sheet).
    sources, current = {}, None
    for line in lines:
        m = re.match(r'\[sub_resource type="TileSetAtlasSource" id="src_(\d+)"\]', line)
        if m:
            current = int(m.group(1))
            continue
        if line.startswith("["):
            current = None
        m = re.match(r"^(\d+):(\d+)/0 = 0$", line)
        if m and current in AUTO_SHEETS:
            sources.setdefault(current, set()).add((int(m.group(1)), int(m.group(2))))

    # One terrain per autotile kind, in sheet order.
    terrains = {FLOOR_SET: [], SIDES_SET: []}   # set -> [(sheet, row)]
    for sheet in sorted(sources):
        first, _ = AUTO_SHEETS[sheet]
        for row in sorted({y for _, y in sources[sheet]}):
            table = kind_table(first + row)
            terrains[FLOOR_SET if table is FLOOR_TABLE else SIDES_SET].append((sheet, row))
    index = {key: (s, i) for s, keys in terrains.items() for i, key in enumerate(keys)}

    out, current = [], None
    for line in lines:
        out.append(line)
        m = re.match(r'\[sub_resource type="TileSetAtlasSource" id="src_(\d+)"\]', line)
        if m:
            current = int(m.group(1))
            continue
        if line.startswith("["):
            current = None
        m = re.match(r"^(\d+):(\d+)/0 = 0$", line)
        if not (m and current in AUTO_SHEETS):
            continue
        x, y = int(m.group(1)), int(m.group(2))
        first, _ = AUTO_SHEETS[current]
        table = kind_table(first + y)
        if x >= len(table) or (table is FLOOR_TABLE and x == 47):
            continue  # the spare lone-tile copy
        tset, terrain = index[(current, y)]
        out.append(f"{x}:{y}/0/terrain_set = {tset}")
        out.append(f"{x}:{y}/0/terrain = {terrain}")
        for bit in peering_bits(table, x):
            out.append(f"{x}:{y}/0/terrains_peering_bit/{bit} = {terrain}")

    # Terrain set definitions go in [resource], after the custom data layer.
    defs = []
    for tset, mode in ((FLOOR_SET, 0), (SIDES_SET, 2)):
        defs.append(f"terrain_set_{tset}/mode = {mode}")
        for i, (sheet, row) in enumerate(terrains[tset]):
            r, g, b = colorsys.hsv_to_rgb((i * 0.618) % 1, 0.6, 0.95)
            defs.append(f'terrain_set_{tset}/terrain_{i}/name = "A{sheet + 1} #{row:02d}"')
            defs.append(f"terrain_set_{tset}/terrain_{i}/color = Color({r:.3f}, {g:.3f}, {b:.3f}, 1)")
    at = max(i for i, l in enumerate(out) if l.startswith("custom_data_layer_0/")) + 1
    out[at:at] = defs
    return "\n".join(out), sum(len(v) for v in terrains.values())


def check_maps(rm_dir):
    """For every autotile cell in every map, compare the shape RPG Maker picked with the neighbours that
    are really there. Where they agree, Godot's terrain painting will pick the same shape."""
    total = same = 0
    worst = {}
    for path in sorted(glob.glob(os.path.join(rm_dir, "Data", "Map[0-9]*.rvdata2"))):
        _, xs, ys, zs, data = table_values(load(path).attrs["data"])

        def tile(x, y, z):
            return data[(z * ys + y) * xs + x] & 0xFFFF

        for z in range(min(zs, 3)):
            for y in range(ys):
                for x in range(xs):
                    t = tile(x, y, z)
                    if t < TILE_ID_A1:
                        continue
                    kind, shape = (t - TILE_ID_A1) // 48, (t - TILE_ID_A1) % 48
                    tbl = kind_table(kind)
                    want = connections(tbl, shape)
                    for (dx, dy), joined in want.items():
                        if dx and dy and tbl is not FLOOR_TABLE:
                            continue
                        if tbl is WATERFALL_TABLE and not dx:
                            continue
                        nx, ny = x + dx, y + dy
                        there = True if not (0 <= nx < xs and 0 <= ny < ys) else \
                            tile(nx, ny, z) >= TILE_ID_A1 and (tile(nx, ny, z) - TILE_ID_A1) // 48 == kind
                        if dx and dy and not (want[(dx, 0)] and want[(0, dy)]):
                            continue  # corners beside an open side don't matter
                        total += 1
                        if there == joined:
                            same += 1
                        else:
                            worst.setdefault(os.path.basename(path), 0)
                            worst[os.path.basename(path)] += 1
    print(f"{same}/{total} neighbour checks agree ({100 * same / total:.1f}%)")
    for name, n in sorted(worst.items(), key=lambda kv: -kv[1]):
        print(f"  {name}: {n} disagree (hand-placed shapes, or kinds RPG Maker joins to each other)")


def main():
    # Every RPG Maker shape must give a different set of connections, apart from the spare lone tile.
    for table, n in ((FLOOR_TABLE, 47), (WALL_TABLE, 16), (WATERFALL_TABLE, 4)):
        seen = {tuple(sorted(peering_bits(table, s))) for s in range(n)}
        assert len(seen) == n, f"{n}-shape table has duplicate connections"
    if "--check" in sys.argv:
        check_maps(sys.argv[sys.argv.index("--check") + 1])
        return
    for path in sorted(glob.glob(os.path.join(ROOT, "resources", "tilesets", "tileset_*.tres"))):
        text, count = terrain_lines_for(path)
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
        print(f"{os.path.basename(path)}: {count} terrains")


if __name__ == "__main__":
    main()
