extends "res://tools/maps/map_builder.gd"
## Builds Professor Yggdrasil's lab (map 56) and stands it in Onett (map 14), on the empty grass south-east of the crossroads.
## The art is tools/tiles/pokemon_lab.gd's.
##
## Run: Godot --headless --path . --script res://tools/maps/build_lab.gd    (-- --force to write the room again)
## Onett is only added to: nothing that was there is moved or replaced. Its events from LabDoor on are written afresh.

const ONETT := "res://data/maps/Map014.json"
const ONETT_SCENE := "res://scenes/maps/Map014.tscn"
const ONETT_TILES := "res://resources/tilesets/tileset_06.tres"
const SOURCE := 10                       # the lab's outside, in Onett's tileset
const AT := Vector2i(54, 61)             # the building's top left corner: seven tiles by four, the door in the middle
# Story flags, by their place in data/database/system.tres. These two are only on while a scene has the visitor here.
const AUDIOGARDEN_HERE := 43
const RIVAL_HERE := 44


func _init() -> void:
	use("lab", "onett_lab")
	lab()
	add_tiles()
	onett()
	quit(1 if failed else 0)


func lab() -> void:
	begin(56, "OnettLab", 21, 16, [Rect2i(4, 4, 13, 9), Rect2i(10, 13, 1, 1)])
	for c: Vector2i in floor_cells: layer_of("Ground").set_cell(c, OBJECTS, Vector2i(int(layout["floor"][0]) + c.x % 2, int(layout["floor"][1]) + c.y % 2))
	walls("lab wall")
	for x in range(4, 17): put("wall shadow", x, 4 if x in [10, 11, 12] else 5, "Ground2")
	put("console", 4, 3); put("computer", 6, 3); put("folders", 8, 3)
	put("charts", 10, 2); put("picture", 12, 2)
	put("shelf", 13, 3); put("shelf B", 15, 3)
	put("crates", 4, 6); put("machine", 5, 5); put("table", 12, 6)
	put("shelf C", 4, 9); put("shelf", 6, 9); put("shelf B", 13, 9); put("shelf C", 15, 9)
	put("plant", 4, 11); put("plant", 16, 11)
	put("mat", 10, 13, "Ground2")
	event("Professor", 10, 6, {sprite = "$Yggdrasil", fixed = true})
	for i in 3: event("Ball%d" % (i + 1), 12 + i, 7)
	event("Machine", 5, 7); event("Machine2", 6, 7)
	event("Console", 4, 4); event("Computer", 6, 4); event("Folders", 8, 4)
	event("Charts", 10, 3); event("Charts2", 11, 3); event("Picture", 12, 3)
	event("Shelf1", 13, 4); event("Shelf2", 15, 4)
	event("Exit", 10, 13, {touch = true, solid = false})
	event("Rival", 10, 12, {sprite = "$BGG_Hooded", facing = 8, only = RIVAL_HERE, scene = false})
	finish(Vector2i(10, 12), [], 14)


## The lab's outside joins Onett's tileset as one more source.
func add_tiles() -> void:
	var text := FileAccess.get_file_as_string(ONETT_TILES)
	if text.contains("lab_outside.png"): return
	var ours := '[sub_resource type="TileSetAtlasSource" id="src_%d"]\nresource_name = "Lab"\ntexture = ExtResource("11")\ntexture_region_size = Vector2i(32, 32)\n' % SOURCE
	for y in 9:
		for x in 9:
			if y < 4 and x > 6: continue
			ours += "%d:%d/0 = 0\n%d:%d/0/custom_data_0 = %d\n" % [x, y, x, y, 0 if y > 3 or Vector2i(x, y) == Vector2i(3, 3) else 15]
	var shadow := '[ext_resource type="Texture2D" path="res://assets/tilesets/shadow.png" id="10"]\n'
	if not text.contains(shadow) or not text.contains("\n[resource]\n"): fail("Onett's tileset isn't laid out as expected"); return
	text = text.replace("load_steps=21", "load_steps=23")
	text = text.replace(shadow, shadow + '[ext_resource type="Texture2D" path="res://assets/tilesets/areas/lab_outside.png" id="11"]\n')
	text = text.replace("\n[resource]\n", "\n" + ours + "\n[resource]\n").strip_edges(false) + '\nsources/%d = SubResource("src_%d")\n' % [SOURCE, SOURCE]
	FileAccess.open(ONETT_TILES, FileAccess.WRITE).store_string(text)


func onett() -> void:
	title = "JRPGTown_2_Onett"
	var text := FileAccess.get_file_as_string(ONETT)
	var from := text.find('"name": "LabDoor"')
	if from < 0: stand(text)
	else:
		from = text.rfind(",\n  {", from)
		text = text.substr(0, from) + "\n ]\n}" + ("\n" if text.ends_with("\n") else "")
	if failed: return
	events = []
	for i in 41: events.append(null)
	event("LabDoor", AT.x + 3, AT.y + 3, {sprite = "$!Lab_Door", touch = true})
	event("LabSign", AT.x + 1, AT.y + 4, {sprite = "$!Lab_Sign", fixed = true})
	event("Audiogarden", 31, 8, {sprite = "Actor2", index = 3, facing = 8, only = AUDIOGARDEN_HERE, scene = false})
	var to := text.rfind("\n ]\n}")
	if to < 0: fail("Onett's file isn't laid out as expected"); return
	var ours := ",\n".join(events.slice(41).map(func(e: Dictionary) -> String: return JSON.stringify(e, " ", false).indent("  ")))
	FileAccess.open(ONETT, FileAccess.WRITE).store_string(text.substr(0, to) + ",\n" + ours + text.substr(to))


## The building, on Onett's map.
func stand(text: String) -> void:
	var map: Node2D = load(ONETT_SCENE).instantiate()
	var over: TileMapLayer = map.get_node("Ground2")
	var upper: TileMapLayer = map.get_node("Upper")
	var taken := {}
	var place := RegEx.create_from_string('"name": "([^"]*)",\\s*"x": (\\d+),\\s*"y": (\\d+)')
	for e in place.search_all(text): taken[Vector2i(int(e.get_string(2)), int(e.get_string(3)))] = e.get_string(1)
	for y in 5:
		for x in 9:
			var c := AT + Vector2i(x - 1, y)
			if over.get_cell_source_id(c) >= 0 or upper.get_cell_source_id(c) >= 0 or taken.has(c): fail("there is something at %s" % c)
			over.set_cell(c, SOURCE, Vector2i(x, y + 4))
	for y in 4:
		for x in 7: upper.set_cell(AT + Vector2i(x, y), SOURCE, Vector2i(x, y))
	if failed: return
	var packed := PackedScene.new()
	packed.pack(map)
	ResourceSaver.save(packed, ONETT_SCENE)
	map.free()
