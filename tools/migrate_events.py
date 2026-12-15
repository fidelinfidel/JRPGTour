"""
One-time migration of built RPG Maker event pages to Dialogue Manager scene files.

Every message is copied word for word: the text is never edited. Only the RPG Maker markup around it
changes shape (a \\n<Name> name box becomes the line's character, faces become [#face=File:N] tags).
The game renders both forms identically, and tests/scene_migration_test.tscn checks that for every line.

Usage (from the project folder):
    python tools/migrate_events.py            # write the .dialogue files, rewrite the map pages
    python tools/migrate_events.py --dry-run  # only print what would be written
    python tools/migrate_events.py lost_woods # only these scene files (the rest are already migrated)

Needs the RPG Maker database in data/db, which was replaced by data/database: to run this again, first
restore it with  git checkout 5bca668 -- data/db  (and delete it again afterwards).

Writes:
    dialogue/<file>.dialogue                     one scene title per migrated event page
    data/maps/MapNNN.json                        each migrated page becomes: comment "scene: file ~ title"
    tools/migration/expected_lines.json          the original messages, for the migration test
"""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# Map id -> scene file, in story order (Acts 0-2 on the Script tab).
FILES = {
    "prologue": [8, 9],
    "jrpg_town": [10, 12, 13, 3, 2, 5, 6],
    "lost_woods": [11],
    "jrpg_town_2": [14],
}


def load(rel):
    with open(os.path.join(ROOT, rel), encoding="utf-8") as f:
        return json.load(f)


def save(rel, obj):
    with open(os.path.join(ROOT, rel), "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(obj, ensure_ascii=False, indent=1))


SYSTEM = load("data/db/System.json")
ACTORS = load("data/db/Actors.json")
ITEMS = load("data/db/Items.json")
WEAPONS = load("data/db/Weapons.json")
ARMORS = load("data/db/Armors.json")
MAPINFOS = load("data/db/MapInfos.json")


class MigrationError(Exception):
    pass


def q(s):
    """A Dialogue Manager string literal."""
    if '"' in s or "\\" in s:
        raise MigrationError(f"can't quote {s!r}")
    return f'"{s}"'


def switch_name(i):
    n = SYSTEM["switches"][i]
    if not n:
        raise MigrationError(f"switch {i} has no name")
    return n


def variable_name(i):
    n = SYSTEM["variables"][i]
    if not n:
        raise MigrationError(f"variable {i} has no name")
    return n


def seconds(frames):
    """Shortest decimal that the API turns back into exactly this many frames."""
    for digits in range(0, 7):
        s = f"{frames / 60:.{digits}f}"
        if max(1, round(float(s) * 60)) == frames:
            return s.rstrip("0").rstrip(".") if "." in s else s
    raise MigrationError(f"can't express {frames} frames")


NAME_BOX = re.compile(r"\\n(r?)<(.*?)>", re.IGNORECASE)
DM_LINE_STARTS = ("using", "if", "elif", "else", "while", "match", "when", "do", "set", "-", "~", "=>", "%")


def edge_spaces(text):
    """Dialogue Manager trims the ends of a line, so leading/trailing spaces from the original are kept
    as {{" "}} expressions, which it puts back when the line is shown."""
    body = text.strip(" ")
    lead = len(text) - len(text.lstrip(" "))
    trail = len(text) - len(text.rstrip(" "))
    if body == "":
        raise MigrationError(f"blank message text {text!r}")
    out = body
    if lead:
        out = '{{"' + " " * lead + '"}}' + out
    if trail:
        out = out + '{{"' + " " * trail + '"}}'
    return out


def encode_text(raw, has_character):
    for bad in ("{{", "}}", "[#", "[[", " =>", "\t"):
        if bad in raw:
            raise MigrationError(f"text contains {bad!r}: {raw!r}")
    if "\\n" in raw:
        raise MigrationError(f"text contains a second \\n code: {raw!r}")
    text = raw.replace(": ", "\\: ")
    text = edge_spaces(text)
    lines = text.split("\n")
    text = "\\n".join(lines)
    if not has_character:
        low = text.lower()
        if any(low == w or low.startswith(w + " ") or (w in "-~%" and low.startswith(w)) for w in DM_LINE_STARTS) \
                or low.startswith("=>"):
            text = "\\" + text
        if text.startswith("#"):
            raise MigrationError(f"text starts with #: {raw!r}")
    return text


def message_line(cmd, lines):
    """One RPG Maker message (101 + its 401 lines) as a Dialogue Manager line, and what the test expects."""
    face, face_index, background, position = cmd["parameters"]
    raw = "\n".join(lines)
    expected = {"text": raw, "face": face, "face_index": face_index, "background": background, "position": position}
    m = NAME_BOX.match(raw)
    if m and m.group(1) == "" and ": " not in m.group(2) and m.group(2).strip() != "":
        character = m.group(2).strip()
        rest = raw[m.end():]
        out = f"{character}: {encode_text(rest, True)}"
    else:
        out = encode_text(raw, False)
    tags = []
    if face:
        tags.append(f"[#face={face}:{face_index}]")
    elif face_index:
        raise MigrationError("face index without a face")
    if position != 2:
        tags.append(f"[#pos={['top', 'middle'][position]}]")
    if background != 0:
        tags.append(f"[#bg={['', 'dim', 'none'][background]}]")
    if tags:
        out += " " + " ".join(tags)
    return out, expected


def who(param, event_names):
    if param == -1:
        return "player"
    if param == 0:
        return "this"
    name = event_names.get(param)
    if not name or list(event_names.values()).count(name) != 1:
        raise MigrationError(f"event {param} has no unique name")
    return name


DIRS = {1: "down", 2: "left", 3: "right", 4: "up"}
FACES = {16: "down", 17: "left", 18: "right", 19: "up"}


def route_text(route):
    if route["repeat"]:
        raise MigrationError("repeating move routes aren't supported")
    steps = []
    for m in route["list"]:
        c, p = m["code"], m["parameters"]
        if c == 0:
            continue
        if c in DIRS:
            word = DIRS[c]
            if steps and re.fullmatch(word + r"( \d+)?", steps[-1]):
                n = int(steps[-1].split()[1]) if " " in steps[-1] else 1
                steps[-1] = f"{word} {n + 1}"
            else:
                steps.append(word)
        elif c == 12:
            steps.append("forward")
        elif c == 14:
            steps.append(f"jump {p[0]} {p[1]}")
        elif c == 15:
            steps.append(f"wait {seconds(p[0])}")
        elif c in FACES:
            steps.append(f"face {FACES[c]}")
        elif c == 25:
            steps.append("face toward player")
        elif c == 26:
            steps.append("face away from player")
        elif c == 29:
            steps.append(f"speed {p[0]}")
        elif c == 37:
            steps.append("through on")
        elif c == 38:
            steps.append("through off")
        elif c == 39:
            steps.append("hide")
        elif c == 40:
            steps.append("show")
        elif c == 41:
            if " " in p[0] or "," in p[0]:
                raise MigrationError(f"graphic name {p[0]!r}")
            steps.append(f"graphic {p[0]} {p[1]}" if p[0] else "graphic none")
        else:
            raise MigrationError(f"move route code {c}")
    return ", ".join(steps)


def condition(p):
    kind = p[0]
    if kind == 0:
        expr = f"Flag({q(switch_name(p[1]))})"
        return expr if p[2] == 0 else f"not {expr}"
    if kind == 1:
        if p[2] != 0:
            raise MigrationError("variable compared with a variable")
        op = ["==", ">=", "<=", ">", "<", "!="][p[4]]
        return f"Counter({q(variable_name(p[1]))}) {op} {p[3]}"
    if kind == 2:
        expr = f"SelfFlag({q(p[1])})"
        return expr if p[2] == 0 else f"not {expr}"
    if kind == 4 and p[2] == 0:
        return f"InParty({q(ACTORS[p[1]]['name'])})"
    raise MigrationError(f"condition {p}")


def audio_args(a, default_volume):
    args = [q(a["name"])]
    if a["volume"] != default_volume or a["pitch"] != 100:
        args.append(str(a["volume"]))
    if a["pitch"] != 100:
        args.append(str(a["pitch"]))
    return ", ".join(args)


class PageConverter:
    def __init__(self, page_list, event_names):
        self.list = page_list
        self.event_names = event_names
        self.i = 0
        self.out = []
        self.expected = []

    def emit(self, depth, text):
        self.out.append("\t" * depth + text)

    def run(self):
        self.block(0, 0)
        if self.i != len(self.list):
            raise MigrationError(f"stopped at command {self.i} of {len(self.list)}")
        return self.out, self.expected

    def block(self, indent, depth):
        """Converts commands at this indent until the block ends (code 0 at this indent, or a sibling
        branch marker at a lower indent)."""
        while self.i < len(self.list):
            cmd = self.list[self.i]
            c, p, ind = cmd["code"], cmd["parameters"], cmd["indent"]
            if ind < indent:
                return
            if ind > indent:
                raise MigrationError(f"unexpected indent at command {self.i}")
            if c == 0:
                self.i += 1
                return
            self.command(cmd, depth)

    def text_lines(self):
        lines = []
        while self.i < len(self.list) and self.list[self.i]["code"] == 401:
            lines.append(self.list[self.i]["parameters"][0])
            self.i += 1
        return lines

    def command(self, cmd, depth):
        c, p, ind = cmd["code"], cmd["parameters"], cmd["indent"]
        self.i += 1
        if c == 101:
            line, expected = message_line(cmd, self.text_lines())
            if self.i < len(self.list) and self.list[self.i]["code"] == 102:
                choice_cmd = self.list[self.i]
                self.i += 1
                choices, cancel = choice_cmd["parameters"]
                expected["choices"] = choices
                expected["cancel"] = cancel
                if cancel:
                    line += f" [#cancel={cancel}]"
                self.emit(depth, line)
                self.expected.append(expected)
                self.choices(choice_cmd, depth)
            else:
                self.emit(depth, line)
                self.expected.append(expected)
        elif c == 102:
            raise MigrationError("choices without a message")
        elif c == 111:
            self.conditional(p, ind, depth)
        elif c == 121:
            for sid in range(p[0], p[1] + 1):
                self.emit(depth, f"do SetFlag({q(switch_name(sid))}{'' if p[2] == 0 else ', false'})")
        elif c == 122:
            if p[3] != 0:
                raise MigrationError(f"variable operand {p}")
            for vid in range(p[0], p[1] + 1):
                name = q(variable_name(vid))
                if p[2] == 0:
                    self.emit(depth, f"do SetCounter({name}, {p[4]})")
                elif p[2] in (1, 2):
                    amount = p[4] if p[2] == 1 else -p[4]
                    self.emit(depth, f"do AddCounter({name}{'' if amount == 1 else f', {amount}'})")
                else:
                    raise MigrationError(f"variable operation {p}")
        elif c == 123:
            self.emit(depth, f"do SetSelfFlag({q(p[0])}{'' if p[1] == 0 else ', false'})")
        elif c in (126, 127, 128):
            table = {126: ITEMS, 127: WEAPONS, 128: ARMORS}[c]
            if p[2] != 0:
                raise MigrationError(f"item amount from a variable {p}")
            name = q(table[p[0]]["name"])
            verb = "GiveItem" if p[1] == 0 else "TakeItem"
            self.emit(depth, f"do {verb}({name}{'' if p[3] == 1 else f', {p[3]}'})")
        elif c == 129:
            name = q(ACTORS[p[0]]["name"])
            if p[1] == 0:
                self.emit(depth, f"do JoinParty({name}{'' if p[2] == 1 else ', false'})")
            else:
                self.emit(depth, f"do LeaveParty({name})")
        elif c == 201:
            if p[0] != 0:
                raise MigrationError("transfer from variables")
            args = [q(MAPINFOS[str(p[1])]["name"]), str(p[2]), str(p[3])]
            facing = {0: "", 2: "down", 4: "left", 6: "right", 8: "up"}[p[4]]
            fade = ["black", "white", "none"][p[5]]
            if facing or fade != "black":
                args.append(q(facing))
            if fade != "black":
                args.append(q(fade))
            self.emit(depth, f"do GoTo({', '.join(args)})")
        elif c == 205:
            route = p[1]
            args = [q(who(p[0], self.event_names)), q(route_text(route))]
            if not route["wait"] or route["skippable"]:
                args.append("true" if route["wait"] else "false")
            if route["skippable"]:
                args.append("true")
            self.emit(depth, f"do Move({', '.join(args)})")
            while self.i < len(self.list) and self.list[self.i]["code"] == 505:
                self.i += 1
        elif c == 211:
            self.emit(depth, "do HidePlayer()" if p[0] == 0 else "do ShowPlayer()")
        elif c == 221:
            self.emit(depth, "do FadeOut()")
        elif c == 222:
            self.emit(depth, "do FadeIn()")
        elif c == 225:
            power, speed, frames, wait = p
            self.emit(depth, f"do Shake({power}, {speed}, {seconds(frames)}{', true' if wait else ''})")
        elif c == 311:
            actor_type, actor, op, operand_type, value, can_kill = p
            if actor_type != 0 or actor != 0 or op != 1 or operand_type != 0:
                raise MigrationError(f"change HP {p}")
            self.emit(depth, f"do HurtParty({value}{', true' if can_kill else ''})")
        elif c == 230:
            self.emit(depth, f"do Wait({seconds(p[0])})")
        elif c == 231:
            num, name, origin, const, x, y, zx, zy, opacity, blend = p
            if const != 0 or zx != zy or blend != 0:
                raise MigrationError(f"picture {p}")
            args = [str(num), q(name), str(x), str(y)]
            if opacity != 255 or zx != 100 or origin:
                args.append(str(opacity))
            if zx != 100 or origin:
                args.append(str(zx))
            if origin:
                args.append("true")
            self.emit(depth, f"do ShowPicture({', '.join(args)})")
        elif c == 235:
            self.emit(depth, f"do ErasePicture({p[0]})")
        elif c == 249:
            self.emit(depth, f"do PlayFanfare({audio_args(p[0], 100)})")
        elif c == 250:
            self.emit(depth, f"do PlaySound({audio_args(p[0], 100)})")
        elif c == 314:
            if p != [0, 0]:
                raise MigrationError(f"recover {p}")
            self.emit(depth, "do HealParty()")
        else:
            raise MigrationError(f"event command {c} {p}")

    def choices(self, choice_cmd, depth):
        ind = choice_cmd["indent"]
        choices, cancel = choice_cmd["parameters"]
        seen = set()
        while self.i < len(self.list):
            cmd = self.list[self.i]
            if cmd["indent"] != ind:
                raise MigrationError("choice branch indent")
            if cmd["code"] == 404:
                self.i += 1
                break
            if cmd["code"] not in (402, 403):
                raise MigrationError(f"expected a choice branch, got {cmd['code']}")
            self.i += 1
            if cmd["code"] == 402:
                index, label = cmd["parameters"]
                if label != choices[index]:
                    raise MigrationError("choice label mismatch")
                seen.add(index)
                self.emit(depth, f"- {encode_text(label, False)}")
            else:
                if cancel != 5:
                    raise MigrationError("cancel branch without cancel type 5")
                seen.add("cancel")
                self.emit(depth, "- Cancel [#cancel_branch]")
            start = len(self.out)
            self.block(ind + 1, depth + 1)
        if seen != set(range(len(choices))) | ({"cancel"} if cancel == 5 else set()):
            raise MigrationError("choice branches don't match the choices")

    def conditional(self, p, ind, depth):
        cond = condition(p)
        body_start = len(self.out)
        self.emit(depth, f"if {cond}")
        self.block(ind + 1, depth + 1)
        has_body = len(self.out) > body_start + 1
        else_lines = []
        if self.i < len(self.list) and self.list[self.i]["code"] == 411 and self.list[self.i]["indent"] == ind:
            self.i += 1
            mark = len(self.out)
            self.block(ind + 1, depth + 1)
            else_lines = self.out[mark:]
            del self.out[mark:]
        if not (self.i < len(self.list) and self.list[self.i]["code"] == 412 and self.list[self.i]["indent"] == ind):
            raise MigrationError("conditional branch without its end")
        self.i += 1
        if not has_body:
            if not else_lines:
                raise MigrationError("conditional with nothing in either branch")
            self.out[body_start] = "\t" * depth + f"if not ({cond})"
            self.out.extend(else_lines)
        elif else_lines:
            self.emit(depth, "else")
            self.out.extend(else_lines)


def title_for(map_name, event, page_index):
    base = re.sub(r"[^A-Za-z0-9]+", "_", f"{map_name}_{event['name']}").strip("_")
    return f"{base}_p{page_index}"


def main():
    dry = "--dry-run" in sys.argv
    only = [a for a in sys.argv[1:] if not a.startswith("--")]
    for name in only:
        if name not in FILES:
            raise MigrationError(f"no scene file called {name}")
    expected_path = os.path.join(ROOT, "tools", "migration", "expected_lines.json")
    expected_all = {}
    if os.path.exists(expected_path):
        with open(expected_path, encoding="utf-8") as f:
            expected_all = {k: v for k, v in json.load(f).items() if not only or k.split("~")[0] not in only}
    for file_name, map_ids in FILES.items():
        if only and file_name not in only:
            continue
        out = [
            "# Migrated word for word from the RPG Maker events on these maps. The words are unchanged:",
            "# a name box became \"Name: \", a face became [#face=File:N], and {{\" \"}} keeps a space that the",
            "# original had at the start or end of a message. One title per event page.",
            "",
        ]
        for map_id in map_ids:
            rel = f"data/maps/Map{map_id:03}.json"
            data = load(rel)
            map_name = MAPINFOS[str(map_id)]["name"]
            events = [e for e in (data["events"].values() if isinstance(data["events"], dict) else data["events"]) if e]
            event_names = {e["id"]: e["name"] for e in events}
            out.append(f"# ---- {map_name} (map {map_id})")
            out.append("")
            for e in sorted(events, key=lambda ev: ev["id"]):
                for pi, page in enumerate(e["pages"]):
                    lst = page["list"]
                    if len(lst) <= 1:
                        continue
                    if lst[0]["code"] == 108 and lst[0]["parameters"][0].startswith("scene:"):
                        raise MigrationError(f"map {map_id} event {e['id']} is already migrated")
                    title = title_for(map_name, e, pi)
                    try:
                        lines, expected = PageConverter(lst, event_names).run()
                    except MigrationError as err:
                        raise MigrationError(f"map {map_id} event {e['id']} {e['name']} page {pi}: {err}") from None
                    out.append(f"~ {title}")
                    out.extend(lines)
                    out.append("=> END")
                    out.append("")
                    expected_all[f"{file_name}~{title}"] = expected
                    page["list"] = [
                        {"_class": "RPG::EventCommand", "indent": 0, "code": 108, "parameters": [f"scene: {file_name} ~ {title}"]},
                        {"_class": "RPG::EventCommand", "indent": 0, "code": 0, "parameters": []},
                    ]
            if not dry:
                save(rel, data)
        text = "\n".join(out).rstrip("\n") + "\n"
        if dry:
            print(text)
        else:
            os.makedirs(os.path.join(ROOT, "dialogue"), exist_ok=True)
            with open(os.path.join(ROOT, "dialogue", f"{file_name}.dialogue"), "w", encoding="utf-8", newline="\n") as f:
                f.write(text)
    if not dry:
        os.makedirs(os.path.join(ROOT, "tools", "migration"), exist_ok=True)
        save("tools/migration/expected_lines.json", expected_all)
    done = {k: v for k, v in expected_all.items() if not only or k.split("~")[0] in only}
    print(f"{sum(len(v) for v in done.values())} messages in {len(done)} scenes")


if __name__ == "__main__":
    main()
