extends SceneTree
## Loads every area tileset and demo map, checks them, and saves what Godot draws.
## Run with a window: Godot --path . --script res://tests/tiles/check_tiles.gd
## Pictures go to user://tiles_<area>_<n>.png (n = two moments, to show moving tiles).

const AREAS := ["city", "sewer", "heist", "tower", "suburb", "island", "norse", "camp"]

func _initialize() -> void:
	var bad := 0
	var views := {}
	for area: String in AREAS:
		var ts: TileSet = load("res://resources/tilesets/area_%s.tres" % area)
		var solid := 0
		var over := 0
		var walk := 0
		var animated := 0
		for s in ts.get_source_count():
			var src: TileSetAtlasSource = ts.get_source(ts.get_source_id(s))
			for i in src.get_tiles_count():
				var id := src.get_tile_id(i)
				if src.get_tile_animation_frames_count(id) > 1: animated += 1
				var data := src.get_tile_data(id, 0)
				var f: int = data.get_custom_data("rm_flags")
				if f & 0x10:
					over += 1
					if data.z_index != 2: bad += 1
				elif f & 0x0F: solid += 1
				else: walk += 1
		# Paint each terrain the way the editor does: a 5x5 blob with one corner missing.
		var painted := 0
		for t in ts.get_terrains_count(0):
			var layer := TileMapLayer.new()
			layer.tile_set = ts
			root.add_child(layer)
			var cells: Array[Vector2i] = []
			for y in 5:
				for x in 5:
					if x < 3 or y < 3: cells.append(Vector2i(x, y))
			layer.set_cells_terrain_connect(cells, 0, t)
			var shapes := {}
			for c in cells:
				var d := layer.get_cell_tile_data(c)
				if d == null or d.terrain != t: bad += 1
				else: shapes[layer.get_cell_atlas_coords(c)] = true
			if shapes.size() >= 10: painted += 1
			else: bad += 1
			layer.free()
		var demo: Node2D = load("res://tests/tiles/demo_%s.tscn" % area).instantiate()
		var used := (demo.get_node("Ground") as TileMapLayer).get_used_rect()
		var missing := 0
		for n in ["Ground", "Ground2", "Upper"]:
			var l: TileMapLayer = demo.get_node(n)
			for c in l.get_used_cells():
				if l.get_cell_tile_data(c) == null: missing += 1
		bad += missing
		var vp := SubViewport.new()
		vp.size = used.size * 32
		vp.canvas_item_default_texture_filter = Viewport.DEFAULT_CANVAS_ITEM_TEXTURE_FILTER_NEAREST
		vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
		vp.add_child(demo)
		root.add_child(vp)
		views[area] = vp
		print("TILES %s solid=%d over=%d walk=%d animated=%d terrains=%d/%d missing=%d" % [area, solid, over, walk, animated, painted, ts.get_terrains_count(0), missing])
	for shot in 2:
		await create_timer(0.35).timeout
		await RenderingServer.frame_post_draw
		for area: String in views:
			views[area].get_texture().get_image().save_png("user://tiles_%s_%d.png" % [area, shot])
	print("TILES RESULT ", "PASS" if bad == 0 else "FAIL %d" % bad)
	quit(0 if bad == 0 else 1)
