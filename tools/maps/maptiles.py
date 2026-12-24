"""Reads any map in the game (scene, tileset and events) for the tools: what is walkable, and what can be reached."""
import base64
import json
import os
import re
import struct

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
_flags = {}


def path(p):
    return os.path.join(ROOT, p.replace("res://", ""))


def tileset_flags(ts):
    """{(source, x, y): RPG Maker passage flags}"""
    if ts not in _flags:
        text = open(path(ts), encoding="utf-8").read()
        ids = {b: int(a) for a, b in re.findall(r'^sources/(\d+) = SubResource\("([^"]+)"\)', text, re.M)}
        out = {}
        for part in text.split("[sub_resource ")[1:]:
            sid = re.search(r'id="([^"]+)"', part)[1]
            if sid in ids:
                for x, y, f in re.findall(r"^(\d+):(\d+)/0/custom_data_0 = (\d+)", part, re.M):
                    out[ids[sid], int(x), int(y)] = int(f)
        _flags[ts] = out
    return _flags[ts]


class Map:
    def __init__(self, map_id):
        self.id = map_id
        text = open(path(f"scenes/maps/Map{map_id:03}.tscn"), encoding="utf-8").read()
        self.flags = tileset_flags(re.search(r'type="TileSet"[^\n]*path="([^"]+)"', text)[1])
        self.layers = {}
        for name, body in re.findall(r'\[node name="(\w+)" type="TileMapLayer"[^\n]*\n(.*?)(?=\n\[|\Z)', text, re.S):
            got = re.search(r'PackedByteArray\("([^"]*)"\)', body)
            raw = base64.b64decode(got[1]) if got else b""
            self.layers[name] = {}
            for i in range(2, len(raw), 12):
                x, y, s, ax, ay, _ = struct.unpack("<hhHHHH", raw[i:i + 12])
                self.layers[name][x, y] = (s, ax, ay)
        self.data = json.load(open(path(f"data/maps/Map{map_id:03}.json"), encoding="utf-8"))
        self.w, self.h, self.events = self.data["width"], self.data["height"], self.data["events"]

    def passable(self, x, y, d):
        """d: 0 down, 1 left, 2 right, 3 up"""
        if not (0 <= x < self.w and 0 <= y < self.h):
            return False
        for layer in ("Upper", "Ground2", "Ground"):
            f = self.flags.get(self.layers[layer].get((x, y)), 0x10)
            if not f & 0x10:
                return not f >> d & 1
        return False

    def solid(self):
        return {(e["x"], e["y"]) for e in self.events if e and any(p["priority_type"] == 1 and not p["through"] for p in e["pages"])}

    def reach(self, start, blocked):
        seen, todo = {start}, [start]
        while todo:
            x, y = todo.pop()
            for d, (dx, dy) in enumerate(((0, 1), (-1, 0), (1, 0), (0, -1))):
                n = x + dx, y + dy
                if n not in seen and n not in blocked and self.passable(x, y, d) and self.passable(*n, 3 - d):
                    seen.add(n)
                    todo.append(n)
        return seen
