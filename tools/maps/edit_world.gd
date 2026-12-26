extends SceneTree
## Changes made to the world map (map 1) since build_world.py laid it out, and its picture for the World Map screen.
##
##   Godot --headless --path . --script res://tools/maps/edit_world.gd                 the changes, then the picture
##   Godot --headless --path . --script res://tools/maps/edit_world.gd -- --picture    only the picture, from the map as it is
##
## The Lost Woods' landmark is beside JRPG Town. Where it was, at the end of the road into the purple woods (66,25), is
## kept clear for another dungeon. The clump of woods between the eyes is bigger: MisterJRPG's lair stands in it.
## Only grass (of any colour) and roads can be walked on: woods, hills, mountains and the eyes are solid.

const SCENE := "res://scenes/maps/Map001.tscn"
const DATA := "res://data/maps/Map001.json"
const PICTURE := "res://assets/graphics/Pictures/WorldMap.png"
const T := 32
const WOODS := 14                       # terrains of area_world.tres
const ROAD := 23
const LANDMARK := Vector2i(3, 1)        # the two trees, on source 5
const OLD := [Vector2i(66, 25), Vector2i(67, 25)]
const NEW := [Vector2i(61, 78), Vector2i(62, 78)]
const TILES := "res://resources/tilesets/area_world.tres"
# Rows of each source that block the way. 1: woods, hills, salt flats. 20: purple and black woods, pupils, mountains.
const SOLID := {1: [4, 6, 24], 20: [3, 4, 5, 6, 7, 8]}


func _init() -> void:
	var map: Node2D = load(SCENE).instantiate()
	if not "--picture" in OS.get_cmdline_user_args(): 
		change(map)
		block()
	picture(map)
	map.free()
	quit()


func change(map: Node2D) -> void:
	var over: TileMapLayer = map.get_node("Ground2")
	var upper: TileMapLayer = map.get_node("Upper")
	for c in OLD: upper.erase_cell(c)
	for c in NEW:
		over.erase_cell(c)
		upper.set_cell(c, 5, LANDMARK)
	lay(over, ROAD, [Rect2i(63, 77, 1, 5), Rect2i(61, 79, 2, 1)])
	lay(over, WOODS, [Rect2i(50, 32, 5, 1), Rect2i(49, 33, 7, 2), Rect2i(50, 35, 5, 1)])
	var packed := PackedScene.new()
	packed.pack(map)
	ResourceSaver.save(packed, SCENE)

	var text := FileAccess.get_file_as_string(DATA)
	for i in 2:
		var at := text.find('"name": "LostWoods%d"' % (i + 1))
		var to := text.find('"pages"', at)
		text = text.substr(0, at) + '"name": "LostWoods%d",\n   "x": %d,\n   "y": %d,\n   ' % [i + 1, NEW[i].x, NEW[i].y] + text.substr(to)
	FileAccess.open(DATA, FileAccess.WRITE).store_string(text)


func block() -> void:
	var lines := FileAccess.get_file_as_string(TILES).split("\n")
	var tile := RegEx.create_from_string("^\\d+:(\\d+)/0/custom_data_0 = (\\d+)$")
	var rows := []
	for i in lines.size():
		if lines[i].begins_with("[sub_resource"): rows = SOLID.get(int(lines[i].get_slice("id=\"src_", 1)), [])
		var found := tile.search(lines[i])
		if found and int(found.get_string(1)) in rows:
			lines[i] = lines[i].get_slice(" = ", 0) + " = %d" % (int(found.get_string(2)) | 0x0f)
	FileAccess.open(TILES, FileAccess.WRITE).store_string("\n".join(lines))


func lay(layer: TileMapLayer, terrain: int, places: Array) -> void:
	var cells: Array[Vector2i] = []
	for r: Rect2i in places:
		for y in r.size.y:
			for x in r.size.x: cells.append(r.position + Vector2i(x, y))
	layer.set_cells_terrain_connect(cells, 0, terrain, true)


## The whole map, four pixels a tile.
func picture(map: Node2D) -> void:
	var size: Vector2i = map.get_node("Ground").get_used_rect().end
	var all := Image.create(size.x * T, size.y * T, false, Image.FORMAT_RGBA8)
	var sheets := {}
	for n in ["Ground", "Ground2", "Upper"]:
		var layer: TileMapLayer = map.get_node(n)
		for c in layer.get_used_cells():
			var id := layer.get_cell_source_id(c)
			var source: TileSetAtlasSource = layer.tile_set.get_source(id)
			if not sheets.has(id):
				sheets[id] = source.texture.get_image()
				if sheets[id].is_compressed(): sheets[id].decompress()
				sheets[id].convert(Image.FORMAT_RGBA8)
			all.blend_rect(sheets[id], source.get_tile_texture_region(layer.get_cell_atlas_coords(c)), c * T)
	for i in 3: all.resize(all.get_width() / 2, all.get_height() / 2, Image.INTERPOLATE_BILINEAR)
	all.convert(Image.FORMAT_RGB8)
	all.save_png(ProjectSettings.globalize_path(PICTURE))
