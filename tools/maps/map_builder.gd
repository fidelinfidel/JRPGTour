extends SceneTree
## What the scripts that build maps in Godot share: laying floor, walls and furniture from an area tileset, events, and
## checking that everything can be walked to before the scene and its JSON are written. See build_sewer.gd.
## Maps belong to Godot's tile editor after that: they are only written again with  -- --force

const OBJECTS := 1
const TOP := ["Upper", "Ground2", "Ground"]

var tiles: TileSet
var layout: Dictionary
var scene_file := ""   # the dialogue file the events' scenes are in
var force := "--force" in OS.get_cmdline_user_args()
var failed := false

# the room being built
var id := 0
var title := ""
var size := Vector2i.ZERO
var stage: Node2D
var floor_cells := {}
var battle_cells := {}
var events := []


## The tileset to build from (resources/tilesets/area_NAME.tres) and the dialogue file.
func use(area_name: String, dialogue: String) -> void:
	tiles = load("res://resources/tilesets/area_%s.tres" % area_name)
	layout = JSON.parse_string(FileAccess.get_file_as_string("res://tools/tiles/layout/%s.json" % area_name))
	scene_file = dialogue


# ---- building

func begin(map: int, map_title: String, w: int, h: int, rooms: Array) -> void:
	id = map
	title = map_title
	size = Vector2i(w, h)
	floor_cells = {}
	battle_cells = {}
	events = []
	for r: Rect2i in rooms:
		for c in area(r.position.x, r.position.y, r.size.x, r.size.y): floor_cells[c] = true
	stage = Node2D.new()
	stage.name = "Map%03d" % map
	for n in ["Ground", "Ground2", "Shadows", "Upper"]:
		var layer := TileMapLayer.new()
		layer.name = n
		layer.tile_set = tiles
		stage.add_child(layer)
		layer.owner = stage
	var people := Node2D.new()
	people.name = "Characters"
	people.y_sort_enabled = true
	stage.add_child(people)
	people.owner = stage


func area(x: int, y: int, w: int, h: int) -> Array:
	var cells := []
	for j in h:
		for i in w: cells.append(Vector2i(x + i, y + j))
	return cells


func layer_of(n: String) -> TileMapLayer:
	return stage.get_node(n)


func ground(terrain_name: String, cells: Array, layer := "Ground") -> void:
	var terrain := -1
	for i in tiles.get_terrains_count(0):
		if tiles.get_terrain_name(0, i) == terrain_name: terrain = i
	if terrain < 0: fail("no terrain " + terrain_name)
	var list: Array[Vector2i] = []
	list.assign(cells)
	layer_of(layer).set_cells_terrain_connect(list, 0, terrain, true)


func put(thing: String, x: int, y: int, layer := "Upper") -> void:
	var r: Array = layout[thing]
	var source: TileSetAtlasSource = tiles.get_source(OBJECTS)
	for j in int(r[3]):
		for i in int(r[2]):
			var cell := Vector2i(int(r[0]) + i, int(r[1]) + j)
			if source.has_tile(cell): layer_of(layer).set_cell(Vector2i(x + i, y + j), OBJECTS, cell)


## A two-tile wall face above every top edge of the floor.
func walls(thing: String) -> void:
	var r: Array = layout[thing]
	var tops := {}
	for c: Vector2i in floor_cells:
		if not floor_cells.has(c + Vector2i.UP): tops[c + Vector2i.UP] = true
	for c: Vector2i in tops:
		var piece := 0 if not tops.has(c + Vector2i.LEFT) else 2 if not tops.has(c + Vector2i.RIGHT) else 1
		for j in 2:
			var p := c - Vector2i(0, j)
			if floor_cells.has(p): fail("wall over the floor at %s" % p)
			layer_of("Ground2").set_cell(p, OBJECTS, Vector2i(int(r[0]) + piece, int(r[1]) + 1 - j))


func zone(x: int, y: int, w: int, h: int) -> void:
	for c in area(x, y, w, h):
		if floor_cells.has(c): battle_cells[c] = true


## o: touch, solid (true), sprite, index, facing (2), animate, fixed, scene (true);
## once: gone after self flag A. gone / also_gone: story flags that take it away. only: the story flag it needs to be there.
## kept: a flag that leaves it there for good, facing up. pulled: a flag that turns it to face left.
func event(event_name: String, x: int, y: int, o := {}) -> void:
	var pages := []
	if o.has("only"): pages.append(page(o, 0, false))
	pages.append(page(o, o.get("only", 0), true))
	if o.has("pulled"): pages.append(page(o.merged({facing = 4}, true), o.pulled, true))
	if o.has("once"): pages.append(page(o, 0, false, true))
	if o.has("gone"): pages.append(page(o, o.gone, false))
	if o.has("also_gone"): pages.append(page(o, o.also_gone, false))
	if o.has("kept"): pages.append(page(o.merged({facing = 8}, true), o.kept, true))
	for p in pages:
		if p.list.size() == 2: p.list[0].parameters = ["scene: %s ~ %s_%s_p0" % [scene_file, title, event_name]]
	events.append({"_class": "RPG::Event", "id": events.size() + 1, "name": event_name, "x": x, "y": y, "pages": pages})


func page(o: Dictionary, flag: int, there: bool, self_flag := false) -> Dictionary:
	var lines := []
	if there and o.get("scene", true): lines.append(command(108))
	lines.append(command(0))
	return {
		"_class": "RPG::Event::Page",
		"condition": {"_class": "RPG::Event::Page::Condition", "switch1_valid": flag > 0, "switch2_valid": false, "variable_valid": false,
			"self_switch_valid": self_flag, "item_valid": false, "actor_valid": false, "switch1_id": maxi(flag, 1), "switch2_id": 1,
			"variable_id": 1, "variable_value": 0, "self_switch_ch": "A", "item_id": 1, "actor_id": 1},
		"graphic": {"_class": "RPG::Event::Page::Graphic", "tile_id": 0, "character_name": o.get("sprite", "") if there else "",
			"character_index": o.get("index", 0) if there else 0, "direction": o.get("facing", 2), "pattern": 1},
		"move_type": 0, "move_speed": 3, "move_frequency": 3,
		"move_route": {"_class": "RPG::MoveRoute", "repeat": true, "skippable": false, "wait": false,
			"list": [{"_class": "RPG::MoveCommand", "code": 25 if not o.get("fixed", false) else 15, "parameters": [] if not o.get("fixed", false) else [40]}, {"_class": "RPG::MoveCommand", "code": 0, "parameters": []}]},
		"walk_anime": true, "step_anime": there and o.get("animate", false), "direction_fix": o.get("fixed", false), "through": not there,
		"priority_type": 1 if there and o.get("solid", true) else 0, "trigger": 1 if o.get("touch", false) else 0, "list": lines,
	}


func command(code: int) -> Dictionary:
	return {"_class": "RPG::EventCommand", "indent": 0, "code": code, "parameters": []}


# ---- checking and saving

func passable(c: Vector2i, drained: bool) -> bool:
	for n in TOP:
		var data := layer_of(n).get_cell_tile_data(c)
		if data == null: continue
		if drained and n == "Ground2" and data.terrain >= 0 and tiles.get_terrain_name(0, data.terrain) == "Sludge": continue
		var flags: int = data.get_custom_data("rm_flags")
		if flags & 0x10: continue
		return flags & 0x0f == 0
	return false


func finish(start: Vector2i, games: Array, parent: int, extra := {}) -> void:
	var block := {}
	for e in events:
		if e.pages[0].priority_type == 1: block[Vector2i(e.x, e.y)] = true
	var seen := {start: true}
	var todo := [start]
	if not passable(start, true): fail("the start %s is blocked" % start)
	while todo:
		var c: Vector2i = todo.pop_back()
		for d in [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]:
			var n: Vector2i = c + d
			if seen.has(n) or block.has(n) or not passable(n, true): continue
			seen[n] = true
			todo.append(n)
			if not Rect2i(Vector2i.ZERO, size).has_point(n): fail("one can walk off the map at %s" % n); return
	for e in events:
		var c := Vector2i(e.x, e.y)
		var near := [c] if not block.has(c) else [c + Vector2i.LEFT, c + Vector2i.RIGHT, c + Vector2i.UP, c + Vector2i.DOWN]
		if not near.any(func(n: Vector2i) -> bool: return seen.has(n)): fail("%s can't be reached" % e.name)
	var lost := floor_cells.keys().filter(func(c: Vector2i) -> bool: return passable(c, true) and not seen.has(c) and not block.has(c))
	print("map %d %s: %d tiles reachable, cut off: %s" % [id, title, seen.size(), lost])

	var regions := []
	for c in area(0, 0, size.x, size.y): regions.append(1 if battle_cells.has(c) else 0)
	var data := {
		"parallax_name": "", "height": size.y, "parallax_sx": 0, "bgm": {"_class": "RPG::BGM", "name": "", "volume": 100, "pitch": 100},
		"tileset_id": 0, "encounter_step": 30, "width": size.x, "bgs": {"_class": "RPG::BGS", "name": "", "volume": 80, "pitch": 100},
		"parallax_loop_y": false, "autoplay_bgm": false, "encounter_list": [], "autoplay_bgs": false, "parallax_show": false,
		"scroll_type": 0, "parallax_loop_x": false, "disable_dashing": false, "parallax_sy": 0, "display_name": "",
		"specify_battleback": false, "note": "", "battleback1_name": "", "battleback2_name": "", "id": id, "name": title,
		"parent_id": parent, "dex_games": games, "monsters": [], "monster_chance": 0, "regions": regions, "events": events,
	}
	data.merge(extra, true)
	var scene_path := "res://scenes/maps/Map%03d.tscn" % id
	if failed: return
	if FileAccess.file_exists(scene_path) and not force:
		print("  already there; use -- --force to make it afresh")
		stage.free()
		return
	var script: Script = load("res://scripts/map/GameMap.cs")
	stage.set_script(script)
	stage.set("MapId", id)
	var scene := PackedScene.new()
	scene.pack(stage)
	var err := ResourceSaver.save(scene, scene_path)
	if err: fail(error_string(err))
	FileAccess.open("res://data/maps/Map%03d.json" % id, FileAccess.WRITE).store_string(JSON.stringify(data, " ", false))
	stage.free()


func fail(what: String) -> void:
	failed = true
	printerr("map %d %s: %s" % [id, title, what])


# ---- adding events to a map that already exists, leaving the rest of it alone

var text := ""
var first := 0


## Reads a map and drops what an earlier run added: the event with this name and all after it. Then event() adds to it.
func open(map: String, map_title: String, ours: String) -> void:
	title = map_title
	text = FileAccess.get_file_as_string("res://data/maps/%s.json" % map)
	var from := text.find('"name": "%s"' % ours)
	if from >= 0: text = text.substr(0, text.rfind(",\n  {", from)) + "\n ]\n}"
	var known: Array = JSON.parse_string(text).events.filter(func(e: Variant) -> bool: return e != null)
	first = 0
	for e in known: first = maxi(first, int(e.id))
	events = []
	for i in first: events.append(null)


func save(map: String) -> void:
	var to := text.rfind("\n ]\n}")
	if to < 0: fail("%s isn't laid out as expected" % map); return
	var added := ",\n".join(events.slice(first).map(func(e: Dictionary) -> String: return JSON.stringify(e, " ", false).indent("  ")))
	FileAccess.open("res://data/maps/%s.json" % map, FileAccess.WRITE).store_string(text.substr(0, to) + ",\n" + added + "\n ]\n}")
