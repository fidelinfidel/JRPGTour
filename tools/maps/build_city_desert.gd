extends SceneTree
## Builds scenes/scenery/CityDesert.tscn: the "wrong city" of the big city's arrival scene, the South Gate
## (map 21) dressed as a desert town. Its streets and buildings line up with the real ones, so flicking between the
## two looks like the same place changing. The tiles are the wedding island's.
##
## Run: Godot --headless --path . --script res://tools/maps/build_city_desert.gd
## After this the scene belongs to Godot's tile editor: it is only written again with  -- --force

const OUT := "res://scenes/scenery/CityDesert.tscn"
const SIZE := Vector2i(34, 26)
const OBJECTS := 1  # the tileset's source for things, as opposed to ground

var tiles: TileSet
var layout: Dictionary
var town: Node2D


func _init() -> void:
	if FileAccess.file_exists(OUT) and not "--force" in OS.get_cmdline_user_args():
		print("%s is already there; use -- --force to make it afresh" % OUT)
		quit(1)
		return
	tiles = load("res://resources/tilesets/area_island.tres")
	layout = JSON.parse_string(FileAccess.get_file_as_string("res://tools/tiles/layout/island.json"))
	town = Node2D.new()
	town.name = "CityDesert"
	for layer_name in ["Ground", "Ground2", "Upper"]:
		var layer := TileMapLayer.new()
		layer.name = layer_name
		layer.tile_set = tiles
		town.add_child(layer)
		layer.owner = town

	ground("Sand", [Rect2i(-1, -1, SIZE.x + 2, SIZE.y + 2)])
	# the real city's streets, on the layer over the sand, which shows through their edges
	ground("Cobbles", [Rect2i(15, -1, 3, SIZE.y + 2), Rect2i(6, 6, 9, 2), Rect2i(3, 12, 28, 2)], "Ground2")
	# an oasis where the sludge is
	ground("Sea", [Rect2i(25, 20, 7, 4), Rect2i(27, 19, 4, 5)], "Ground2")

	# inside the wall
	for at in [Vector2i(1, 0), Vector2i(24, 7)]: put("dome house", at)
	for at in [Vector2i(3, 7), Vector2i(27, 0)]: put("white house", at)
	put("dome house", Vector2i(20, 0))
	put("bell tower", Vector2i(12, 7))
	put("bell tower", Vector2i(18, 7))
	put("fruit stall", Vector2i(9, 4))  # where the real city keeps its cart
	put("palm tree", Vector2i(8, 0))
	put("palm tree", Vector2i(30, 8))
	put("palm tree", Vector2i(21, 6))
	for at in [Vector2i(9, 9), Vector2i(10, 9), Vector2i(7, 5), Vector2i(26, 5), Vector2i(19, 5)]: put("amphora", at)

	# the wall
	for x in [0, 3, 6, 9]: put("low wall", Vector2i(x, 14))
	put("low wall", Vector2i(12, 14))
	for x in [18, 21, 24, 27, 30, 33]: put("low wall", Vector2i(x, 14))

	# outside
	for at in [Vector2i(1, 16), Vector2i(12, 16), Vector2i(22, 16), Vector2i(29, 15), Vector2i(5, 21), Vector2i(23, 20)]: put("palm tree", at)
	put("parasol", Vector2i(8, 17))
	put("parasol", Vector2i(19, 21))
	for at in [Vector2i(11, 19), Vector2i(19, 17), Vector2i(20, 17), Vector2i(4, 18)]: put("amphora", at)
	for at in [Vector2i(13, 22), Vector2i(20, 19), Vector2i(3, 23), Vector2i(10, 23), Vector2i(26, 17)]: put("shells", at, "Ground2")

	DirAccess.make_dir_recursive_absolute("res://scenes/scenery")
	var scene := PackedScene.new()
	scene.pack(town)
	var err := ResourceSaver.save(scene, OUT)
	print("saved %s: %s" % [OUT, error_string(err)])
	town.free()
	quit(err)


func ground(terrain_name: String, areas: Array, layer := "Ground") -> void:
	var terrain := -1
	for i in tiles.get_terrains_count(0):
		if tiles.get_terrain_name(0, i) == terrain_name: terrain = i
	assert(terrain >= 0, "no terrain " + terrain_name)
	var cells := {}
	for area: Rect2i in areas:
		for y in range(area.position.y, area.end.y):
			for x in range(area.position.x, area.end.x): cells[Vector2i(x, y)] = true
	var list: Array[Vector2i] = []
	list.assign(cells.keys())
	town.get_node(layer).set_cells_terrain_connect(list, 0, terrain, true)


func put(thing: String, at: Vector2i, layer := "Upper") -> void:
	var r: Array = layout[thing]
	for y in int(r[3]):
		for x in int(r[2]):
			var cell := Vector2i(int(r[0]) + x, int(r[1]) + y)
			var source: TileSetAtlasSource = tiles.get_source(OBJECTS)
			if source.has_tile(cell): town.get_node(layer).set_cell(at + Vector2i(x, y), OBJECTS, cell)
