extends SceneTree
## Builds dungeon 2, the sewers (maps 47-51): Outfall, Maze, Pump Room, Overflow Hall and Throne Room.
## Writes each map's scene and its JSON, after checking that everything in it can be walked to.
##
## Run: Godot --headless --path . --script res://tools/maps/build_sewer.gd
## After this the maps belong to Godot's tile editor: they are only written again with  -- --force
##
## Region 1 is where random battles happen. "dex_games" are the tour games a room throws at the party, "monsters" its
## monsters and "monster_chance" how often (percent) a battle is one of those. "channels" are the Pump Room's: see
## scripts/map/SewerPump.cs.

const OBJECTS := 1
const TOP := ["Upper", "Ground2", "Ground"]
# Story flags, by their place in data/database/system.tres.
const LEVER_A := 18
const LEVER_B := 19
const LEVER_C := 20
const FEATHER := 21
const AMBUSH := 22
const MET_2B := 23
const RAID := 24
const RAID_BEATEN := 25
const CLEARED := 12
const LITTER := 28

var tiles: TileSet = load("res://resources/tilesets/area_sewer.tres")
var layout: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://tools/tiles/layout/sewer.json"))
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


func _init() -> void:
	outfall()
	maze()
	pump_room()
	overflow_hall()
	throne_room()
	quit(1 if failed else 0)


# ---- the rooms

func outfall() -> void:
	begin(47, "SewerOutfall", 26, 24, [Rect2i(3, 4, 20, 14), Rect2i(11, 18, 4, 5)])
	ground("Brick walkway", floor_cells.keys())
	ground("Sludge", area(3, 9, 20, 3))
	ground("Slime", area(4, 13, 4, 3) + area(18, 5, 3, 3), "Ground2")
	walls("brick wall")
	put("tunnel arch", 12, 1, "Ground2")
	put("sludge outflow", 4, 2, "Ground2")
	put("barred pipe", 18, 2, "Ground2")
	put("plank bridge upright", 8, 9, "Ground2"); put("plank bridge upright", 18, 9, "Ground2")
	put("wall lamp", 9, 2); put("wall lamp", 16, 2)
	put("warning sign", 10, 15); put("rusty ladder", 21, 1)
	put("toilet", 21, 4); put("toilet paper", 20, 5); put("plunger", 22, 13)
	put("poop heap", 3, 6); put("poop", 20, 16); put("poop small", 15, 13)
	for p in [Vector2i(3, 16), Vector2i(4, 17), Vector2i(3, 17), Vector2i(22, 17), Vector2i(21, 17)]: put("barrel", p.x, p.y)
	put("leaking drum", 22, 7); put("sewer mushrooms", 6, 17); put("crate", 11, 4)
	put("green footprints", 13, 14, "Ground2"); put("green footprints", 8, 8, "Ground2"); put("puddle", 14, 6, "Ground2")
	put("floor grate", 13, 17, "Ground2"); put("fish bones", 16, 16, "Ground2")
	zone(3, 4, 20, 14)
	event("Tunnel", 13, 3, {touch = true})
	event("Sukamon", 9, 6, {sprite = "$Sukamon", animate = true, once = true})
	event("Numemon", 18, 13, {sprite = "$Numemon", animate = true, once = true})
	for i in 4: event("Exit%d" % (i + 1), 11 + i, 22, {touch = true, solid = false})
	finish(Vector2i(13, 21), range(36, 42), 27)


## Twenty islands in the sludge. LINKS joins them so that there is one way through, and seven dead ends.
func maze() -> void:
	const LINKS := [
		[2, 3, 1, 3], [1, 3, 0, 3], [0, 3, 0, 2], [0, 2, 1, 2], [1, 2, 1, 1], [1, 1, 2, 1], [2, 1, 2, 0], [2, 0, 3, 0],
		[3, 0, 3, 1], [3, 1, 4, 1], [4, 1, 4, 0],
		[2, 3, 3, 3], [3, 3, 4, 3], [4, 3, 4, 2], [4, 2, 3, 2], [1, 2, 2, 2], [1, 1, 0, 1], [0, 1, 0, 0], [2, 0, 1, 0],
	]
	begin(48, "SewerMaze", 31, 30, [Rect2i(2, 4, 27, 21), Rect2i(14, 25, 3, 4)])
	ground("Brick walkway", floor_cells.keys())
	var sludge := {}
	for c in area(2, 4, 27, 21): sludge[c] = true
	for col in 5:
		for row in 4:
			for c in area(2 + col * 6, 4 + row * 6, 3, 3): sludge.erase(c)
	for c in area(14, 23, 3, 2): sludge.erase(c)
	ground("Sludge", sludge.keys())
	for l in LINKS:
		var a := Vector2i(mini(l[0], l[2]), mini(l[1], l[3]))
		if l[0] == l[2]: put("plank bridge upright", 2 + a.x * 6 + 1, 4 + a.y * 6 + 3, "Ground2")
		else: put("plank bridge", 2 + a.x * 6 + 3, 4 + a.y * 6 + 1, "Ground2")
	walls("mossy wall")
	put("tunnel arch", 26, 1, "Ground2")
	put("sludge outflow", 11, 2, "Ground2"); put("sludge outflow", 23, 2, "Ground2"); put("sludge outflow", 5, 2, "Ground2")
	put("wall lamp", 15, 2); put("wall lamp", 21, 2); put("wall lamp", 9, 2)
	# the dead ends
	put("barrel", 3, 4); put("barrel", 4, 4); put("barrel", 4, 5)
	put("golden toilet", 8, 4); put("rubber duck", 10, 4)
	put("dinner table", 15, 16); put("sewer mushrooms", 16, 18)
	put("poop heap", 20, 16); put("toilet paper", 22, 16)
	put("crate", 28, 22); put("barrel", 28, 24); put("poop", 28, 16)
	put("poop small", 2, 22); put("puddle", 9, 17, "Ground2"); put("fish bones", 21, 11, "Ground2"); put("poop small", 2, 10)
	put("green footprints", 15, 22, "Ground2"); put("green footprints", 27, 11, "Ground2")
	zone(2, 4, 27, 21)
	event("Tunnel", 27, 3, {touch = true})
	event("BarrelChan", 2, 4)
	event("GoldenToilet", 8, 5)
	for i in 3: event("Exit%d" % (i + 1), 14 + i, 28, {touch = true, solid = false})
	finish(Vector2i(15, 27), [42, 44, 46, 47, 48, 49, 50], 47)


## Left: three channels between Miza_Waltz's levers and his feather. Right: the way on, whether they are solved or not.
func pump_room() -> void:
	begin(49, "SewerPumpRoom", 27, 25, [Rect2i(3, 4, 9, 16), Rect2i(12, 16, 3, 3), Rect2i(15, 9, 9, 11), Rect2i(18, 20, 4, 4)])
	ground("Brick walkway", floor_cells.keys())
	var channels := [Rect2i(3, 6, 9, 2), Rect2i(3, 9, 9, 2), Rect2i(3, 12, 9, 2)]
	for c: Rect2i in channels:
		var cells := area(c.position.x, c.position.y, c.size.x, c.size.y)
		ground("Slab floor", cells)
		ground("Sludge", cells, "Ground2") # SewerPump takes this off while the channel is drained
	walls("brick wall")
	put("tunnel arch", 18, 6, "Ground2")
	put("copper pipe", 3, 2, "Ground2"); put("copper pipe", 6, 2, "Ground2"); put("copper pipe", 9, 2, "Ground2")
	put("wall lamp", 16, 7); put("wall lamp", 22, 7)
	put("dripping pipe", 11, 14); put("sluice gate", 22, 9); put("dripping pipe", 15, 9)
	put("sludge fountain", 15, 11)
	put("golden toilet", 4, 3)
	for p in [Vector2i(3, 19), Vector2i(4, 19), Vector2i(3, 18), Vector2i(23, 19), Vector2i(23, 18), Vector2i(15, 19)]: put("barrel", p.x, p.y)
	put("leaking drum", 23, 14); put("toilet", 22, 15); put("crate", 11, 19)
	put("floor grate", 19, 14, "Ground2"); put("floor grate", 20, 14, "Ground2"); put("puddle", 21, 18, "Ground2"); put("green footprints", 19, 11, "Ground2")
	zone(15, 9, 9, 11)
	zone(3, 14, 12, 6)
	event("Tunnel", 19, 8, {touch = true})
	event("LeverA", 5, 16, {sprite = "$!Sewer_Lever", fixed = true, pulled = LEVER_A})
	event("LeverB", 7, 16, {sprite = "$!Sewer_Lever", fixed = true, pulled = LEVER_B})
	event("LeverC", 9, 16, {sprite = "$!Sewer_Lever", fixed = true, pulled = LEVER_C})
	event("Miza_Waltz", 11, 17, {sprite = "$Miza_Reading", animate = true, gone = FEATHER})
	event("Feather", 7, 4, {sprite = "$!Sewer_Feather", fixed = true, animate = true, gone = FEATHER})
	# 2B's scene: the Numemon come out of the walls
	var spots := [Vector2i(18, 10), Vector2i(20, 10), Vector2i(17, 12), Vector2i(21, 12), Vector2i(18, 14), Vector2i(20, 14)]
	for i in spots.size(): event("Horde%d" % (i + 1), spots[i].x, spots[i].y, {sprite = "$Numemon", animate = true, only = AMBUSH, scene = false})
	event("2B", 19, 10, {sprite = "$2B", only = MET_2B, scene = false, solid = false})
	for i in 4: event("Exit%d" % (i + 1), 18 + i, 23, {touch = true, solid = false})
	finish(Vector2i(19, 22), [43, 51, 52, 53, 54], 48, {channels = channels.map(func(c: Rect2i) -> Array: return [c.position.x, c.position.y, c.size.x, c.size.y])})


## A narrow walk between two overflows: nowhere to go when the raid comes in behind.
func overflow_hall() -> void:
	begin(50, "SewerOverflow", 26, 27, [Rect2i(3, 4, 20, 17), Rect2i(11, 21, 4, 5)])
	ground("Brick walkway", floor_cells.keys())
	ground("Sludge", area(3, 9, 6, 9) + area(17, 9, 6, 9))
	walls("brick wall")
	put("boss door", 11, 0, "Ground2")
	put("sludge outflow", 4, 2, "Ground2"); put("sludge outflow", 19, 2, "Ground2")
	put("wall lamp", 9, 2); put("wall lamp", 16, 2)
	put("sludge mounds", 5, 6); put("poop heap", 20, 6); put("toilet", 3, 5); put("toilet", 22, 4)
	put("warning sign", 9, 5); put("poop", 16, 6)
	for p in [Vector2i(3, 20), Vector2i(4, 20), Vector2i(22, 20), Vector2i(21, 20), Vector2i(22, 19)]: put("barrel", p.x, p.y)
	put("sewer mushrooms", 6, 19); put("crate", 19, 19)
	put("round drain", 12, 7, "Ground2"); put("round drain", 13, 7, "Ground2"); put("fish bones", 10, 15, "Ground2"); put("puddle", 15, 11, "Ground2")
	zone(3, 4, 20, 17)
	event("BossDoor1", 12, 3, {touch = true}); event("BossDoor2", 13, 3, {touch = true})
	for i in 8: event("Raid%d" % (i + 1), 9 + i, 12, {touch = true, solid = false, gone = RAID_BEATEN})
	for i in 3: event("Raider%d" % (i + 1), 11 + i, 24, {sprite = ["People1", "People2", "People3"][i], index = [0, 2, 5][i], facing = 8, only = RAID, scene = false, solid = false})
	event("ManaDryad", 14, 24, {sprite = "$ManaDryad", facing = 8, only = RAID, scene = false, solid = false})
	for i in 4: event("Exit%d" % (i + 1), 11 + i, 25, {touch = true, solid = false})
	finish(Vector2i(12, 24), range(55, 61), 49)


func throne_room() -> void:
	begin(51, "SewerThroneRoom", 24, 25, [Rect2i(3, 4, 18, 14), Rect2i(10, 18, 4, 6)])
	ground("Slab floor", floor_cells.keys())
	ground("Sludge", area(3, 4, 3, 12) + area(18, 4, 3, 12))
	ground("Slime", area(8, 6, 8, 5) + area(9, 11, 6, 2), "Ground2")
	walls("mossy wall")
	put("sludge outflow", 3, 2, "Ground2"); put("sludge outflow", 18, 2, "Ground2")
	put("wall lamp", 8, 2); put("wall lamp", 15, 2)
	put("poop throne", 10, 2)
	put("golden toilet", 7, 4); put("golden toilet", 16, 4)
	put("sludge fountain", 6, 12); put("sludge fountain", 15, 12)
	put("poop heap", 7, 7); put("poop", 16, 8)
	put("toilet paper", 8, 5); put("plunger", 15, 5)
	for p in [Vector2i(3, 17), Vector2i(4, 17), Vector2i(20, 17), Vector2i(19, 17)]: put("barrel", p.x, p.y)
	event("Boss", 11, 8, {sprite = "$!Sewer_Boss", fixed = true, animate = true, gone = LITTER, also_gone = CLEARED})
	# Crono's finale. The mound stays for good.
	event("Litter", 11, 8, {sprite = "$!Sewer_Litter", only = LITTER, scene = false, facing = 2, kept = CLEARED})
	event("Crono", 12, 11, {sprite = "$Crono", only = LITTER, scene = false, solid = false, facing = 8, gone = CLEARED})
	for i in 4: event("Exit%d" % (i + 1), 10 + i, 23, {touch = true, solid = false})
	finish(Vector2i(11, 22), [], 50)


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
		if p.list.size() == 2: p.list[0].parameters = ["scene: sewers ~ %s_%s_p0" % [title, event_name]]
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
		"parent_id": parent, "dex_games": games, "monsters": ["Sukamon", "Sukamon;Numemon", "Numemon;Numemon;Numemon", "Sewer Rat"],
		"monster_chance": 30, "regions": regions, "events": events,
	}
	data.merge(extra)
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
