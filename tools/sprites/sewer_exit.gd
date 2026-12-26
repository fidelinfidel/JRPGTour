extends SceneTree
## The way out of the sewers, two sheets whose rows are the steps of an animation:
##   $!Sewer_Throne  the poop throne splitting open, from up to down: facing up it is whole, left cracked, right parting, and
##                   down open, with a ladder up the shaft behind it (down, because things turn to face whoever touches them)
##   $!Sewer_Grate   the drain in The Works being pushed aside from below: down shut, left rattling, right half open, up open
## Made from the throne's own tile and the city's grate, so they line up with the maps.
##
## Run: Godot --headless --path . --script res://tools/sprites/sewer_exit.gd
## then: Godot --headless --path . --import

const OUT := "res://assets/graphics/Characters/"


func _init() -> void:
	throne()
	grate()
	quit()


func tile(area: String, thing: String) -> Image:
	var r: Array = JSON.parse_string(FileAccess.get_file_as_string("res://tools/tiles/layout/%s.json" % area))[thing]
	var sheet := Image.load_from_file(ProjectSettings.globalize_path("res://assets/tilesets/areas/%s_objects.png" % area))
	sheet.convert(Image.FORMAT_RGBA8)
	return sheet.get_region(Rect2i(int(r[0]) * 32, int(r[1]) * 32, int(r[2]) * 32, int(r[3]) * 32))


func throne() -> void:
	const W := 128
	const H := 128
	var art := tile("sewer", "poop throne")
	var sheet := Image.create(W * 3, H * 4, false, Image.FORMAT_RGBA8)
	for row in 4:
		var cell := Image.create(W, H, false, Image.FORMAT_RGBA8)
		var wide: float = [17.0, 1.5, 9.0, 0.0][row]
		for y in H:
			# Narrow at the tip, widest at the seat: the two halves lean apart. The crack itself is jagged.
			var gap := wide * clampf((y - 14) / 44.0, 0.0, 1.0)
			var middle := 48 + int([0, 1, 2, 1, 0, -1, -2, -1][(y / 3) % 8]) * (1 if wide > 0.0 else 0)
			for x in 96:
				var c := art.get_pixel(x, y)
				if c.a == 0: continue
				var to := x + 16 + int(-gap if x < middle else gap)
				if to >= 0 and to < W: cell.set_pixel(to, y, c)
			if gap < 1.0: continue
			for x in range(middle + 16 - int(gap), middle + 16 + int(gap)):
				if y > 121: continue
				cell.set_pixel(x, y, shaft(x - 64, y, gap))
			for edge in [middle + 15 - int(gap), middle + 16 + int(gap)]:
				if y < 122: cell.set_pixel(edge, y, Color("1c1014"))
		for frame in 3: sheet.blit_rect(cell, Rect2i(0, 0, W, H), Vector2i(frame * W, row * H))
	sheet.save_png(OUT + "$!Sewer_Throne.png")


## Bricks in the dark, daylight falling from above, and a ladder.
func shaft(x: int, y: int, gap: float) -> Color:
	var light := clampf(1.0 - (y - 20) / 105.0, 0.0, 1.0)
	var c := Color("141a18").lerp(Color("fff0b0"), light * light * 0.9)
	if y % 8 == 0 or (x + (4 if (y / 8) % 2 else 0) + 64) % 12 == 0: c = c.darkened(0.25)
	if gap > 8.0 and absi(x) in [8, 9]: c = Color("8a6414") if absi(x) == 8 else Color("4a3008")
	elif gap > 8.0 and absi(x) < 8 and y % 9 < 2: c = Color("c49a24") if y % 9 == 0 else Color("6a4810")
	return c


func grate() -> void:
	const W := 96
	const H := 64
	var lid := tile("city", "grate").get_region(Rect2i(0, 0, 32, 32))
	var sheet := Image.create(W * 3, H * 4, false, Image.FORMAT_RGBA8)
	for row in 4:
		var cell := Image.create(W, H, false, Image.FORMAT_RGBA8)
		if row > 0:
			for y in range(3, 29):
				for x in range(2, 30):
					var c := Color("0c0e12") if y > 8 else Color("2c3038")          # the near wall of the shaft catches the light
					if x in [2, 29] or y in [3, 28]: c = Color("4c5460")
					cell.set_pixel(32 + x, 32 + y, c)
		var shift: Vector2i = [Vector2i(0, 0), Vector2i(2, -4), Vector2i(15, -3), Vector2i(30, 0)][row]
		if row > 0: # its shadow
			for y in 32:
				for x in 32:
					var p := Vector2i(33 + x, 34 + y) + shift
					if lid.get_pixel(x, y).a > 0 and p.y < H and p.x < W: cell.set_pixelv(p, cell.get_pixelv(p).blend(Color(0, 0, 0, 0.4)))
		cell.blend_rect(lid, Rect2i(0, 0, 32, 32), Vector2i(32, 32) + shift)
		for frame in 3: sheet.blit_rect(cell, Rect2i(0, 0, W, H), Vector2i(frame * W, row * H))
	sheet.save_png(OUT + "$!Sewer_Grate.png")
