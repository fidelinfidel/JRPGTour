extends "res://tools/sprites/art_kit.gd"
## The art of the poisoned dinner at Fidel's city inn (dialogue/dinner.dialogue). Rows are steps, not directions:
##   $!Meal_NAME      each of the party in their own seat at the round table: down sitting, left woozy, right passed out (Crono: up is just his stool)
##   $!Meal_Pizza     on the table: down whole, left half eaten
##   $!Meal_Sauce     the pot on the kitchen counter: down red, left being poisoned, right green, up red again, almost
##   $!Meal_Slice     the slice Fidel drops
##   $!Robe           an empty robe on the floor
##   $!Kitchen_Door  the door behind Fidel's counter: down shut, left ajar, right and up open
##   $Hooded_Vial     the hooded Mayor with the vial: down and left held up, right pouring
## The party are cut out of their walking sprites, so run it again when one of those changes.
##
## Run: Godot --headless --path . --script res://tools/sprites/meal_assets.gd
## then: Godot --headless --path . --import

const CELL := Vector2i(48, 64)
const ROBE := ["1c1630", "2c2348", "3f3462", "54487e", "6e62a0"]
const PORRIDGE := ["1c5a1c", "2f8a2a", "54c040", "8cec60", "d8ffa0"]
const DOUGH := ["7a4a1c", "a86c2c", "d49a48", "ecc070", "fce0a0"]


func _init() -> void:
	# How many rows of each one's sprite are head.
	seat("Cracen", "top", 19)
	seat("Deformed", "top", 18)
	seat("ManaDryad", "left", 19)
	seat("MisterJRPG", "right", 19)
	seat("Crono", "bottom", 0)
	pizza()
	sauce()
	slice()
	robe()
	vial()
	door()
	quit()


## One standing picture, by the row it is in: 0 down, 1 left, 2 right, 3 up.
func pose(who: String, row: int) -> Image:
	var sheet := Image.load_from_file(ProjectSettings.globalize_path(CHARACTERS + "$%s.png" % who))
	sheet.convert(Image.FORMAT_RGBA8)
	return sheet.get_region(Rect2i(32, row * 32, 32, 32))


func part(from: Image, top: int, bottom: int) -> Image:
	return from.get_region(Rect2i(0, top, 32, bottom - top))


## The cell's bottom is the bottom of the tile the event stands on. Those at the top of the table stand on the table's
## own upper row, so that a head can lie on it.
func seat(who: String, side: String, head: int) -> void:
	var sheet := Image.create(CELL.x * 3, CELL.y * 4, false, Image.FORMAT_RGBA8)
	for step in 4:
		var c := Image.create(CELL.x, CELL.y, false, Image.FORMAT_RGBA8)
		var out := step >= 2
		var nod := 2 if step == 1 else 0
		match side:
			"top":
				var body := pose(who, 0)
				if out:
					lay(c, part(body, head - 1, 27), Vector2i(8, 29))
					lay(c, part(pose(who, 3), 0, head), Vector2i(8, 26))
				else:
					lay(c, part(body, head, 27), Vector2i(8, 9 + head))
					lay(c, part(body, 0, head), Vector2i(8 + nod, 9 + nod))
			"left", "right":
				var right := side == "right"
				var body := pose(who, 1 if right else 2)
				var way := -1 if right else 1
				if out:
					lay(c, part(body, head - 2, 27), Vector2i(8, 36))
					var face := part(body, 0, head)
					face.rotate_90(COUNTERCLOCKWISE if right else CLOCKWISE)
					lay(c, face, Vector2i(24 + way * 9 - face.get_width() / 2, 19))
				else:
					lay(c, part(body, head, 27), Vector2i(8, 17 + head))
					lay(c, part(body, 0, head), Vector2i(8 + nod * way, 17 + nod))
			"bottom":
				var city: Array = JSON.parse_string(FileAccess.get_file_as_string("res://tools/tiles/layout/city.json"))["stool"]
				var things := Image.load_from_file(ProjectSettings.globalize_path("res://assets/tilesets/areas/city_objects.png"))
				things.convert(Image.FORMAT_RGBA8)
				lay(c, things.get_region(Rect2i(int(city[0]) * 32, int(city[1]) * 32, 32, 32)), Vector2i(8, 32))
				var cat := pose(who, 1 if out else 3)
				if out: cat.flip_y()                                          # four paws in the air
				if step < 3: lay(c, cat, Vector2i(8 + nod, 17 if out else 10 + nod))
		for frame in 3: sheet.blit_rect(c, Rect2i(Vector2i.ZERO, CELL), Vector2i(frame * CELL.x, step * CELL.y))
	sheet.save_png(CHARACTERS + "$!Meal_%s.png" % who)


func lay(on: Image, what: Image, where: Vector2i) -> void:
	on.blend_rect(what, Rect2i(Vector2i.ZERO, what.get_size()), where)


## Every cell of a sheet: draw is called with the frame (0 to 2) and the row (0 to 3).
func sheet_of(file: String, cell: Vector2i, draw: Callable) -> void:
	start(cell * Vector2i(3, 4))
	s = 1.0
	for row in 4:
		for frame in 3:
			var corner := cell * Vector2i(frame, row)
			at = Vector2(corner)
			clip = Rect2i(corner, cell)
			draw.call(frame, row)
			outline(Rect2i(corner, cell))
	clip = Rect2i(0, 0, 4096, 4096)
	img.save_png(CHARACTERS + file + ".png")


func pizza() -> void:
	# Its event is on the table's lower right tile: the empty part of the cell puts it in the middle of the table.
	sheet_of("$!Meal_Pizza", Vector2i(80, 56), func(_frame: int, row: int) -> void:
		ball(24, 17, 21, 10, STEEL)
		ball(24, 15, 18, 8, DOUGH)
		flat(24, 14.5, 15, 6.2, "c83c20")
		flat(24, 14, 14, 5.4, "f0c048")
		for p: Vector2 in [Vector2(15, 14), Vector2(21, 11), Vector2(22, 17), Vector2(29, 12), Vector2(33, 15), Vector2(28, 17)]: flat(p.x, p.y, 2.4, 1.5, "b02c20")
		if row > 0:
			for y in range(4, 28):
				for x in range(24, 46):
					if absf(y - 15) < (x - 22) * 0.8 and x < 43 and Vector2((x - 24) / 18.5, (y - 15) / 8.8).length() < 1.0: dot(int(at.x) + x, int(at.y) + y, Color(STEEL[3 if (x + y) % 9 else 2])))


func sauce() -> void:
	sheet_of("$!Meal_Sauce", Vector2i(32, 48), func(frame: int, row: int) -> void:
		ball(16, 34, 13, 11, STEEL)
		flat(16, 27, 12, 5, "1c2434")
		flat(16, 27.5, 10.5, 3.9, ["a82818", "a82818", "3fa030", "a03018"][row])
		flat(13, 26.5, 5, 1.6, ["d85030", "7ca030", "84e058", "b86030"][row])
		if row == 1: flat(12, 27, 6, 2.4, "58c840")
		if row in [1, 2]:                                                             # it bubbles
			for i in 3: ball(9 + i * 6 + frame, 24 - (frame + i) % 3 * 5, 2.2, 2.2, PORRIDGE)
		ball(3, 33, 2, 3, STEEL); ball(29, 33, 2, 3, STEEL))


func slice() -> void:
	sheet_of("$!Meal_Slice", Vector2i(32, 32), func(_frame: int, _row: int) -> void:
		for y in 12:
			for x in range(int(y * 0.75), int(20 - y * 0.75)): dot(int(at.x) + 6 + x, int(at.y) + 14 + y, Color(DOUGH[2] if y < 3 else "f0c048"))
		flat(12, 19, 2, 1.6, "b02c20"); flat(18, 19, 2, 1.6, "b02c20"); flat(15, 23, 1.6, 1.3, "b02c20"))


func robe() -> void:
	sheet_of("$!Robe", Vector2i(32, 32), func(_frame: int, _row: int) -> void:
		ball(16, 26, 14, 5, ROBE); ball(10, 24, 8, 4, ROBE); ball(21, 23, 8, 4.5, ROBE); ball(16, 21, 6, 4, ROBE)
		flat(17, 22, 3, 1.8, "0c0a18"))


func vial() -> void:
	const W := Vector2i(64, 40)
	start(W * Vector2i(3, 4))
	s = 1.0
	for row in 4:
		for frame in 3:
			var corner := W * Vector2i(frame, row)
			var c := Image.create(W.x, W.y, false, Image.FORMAT_RGBA8)
			lay(c, pose("BGG_Hooded", [0, 1, 2, 3][row]), Vector2i(16, 8))
			img.blit_rect(c, Rect2i(Vector2i.ZERO, W), corner)
			at = Vector2(corner)
			clip = Rect2i(corner, W)
			if row < 2:                                                                    # held up to the light
				var x := 32.0 if row == 0 else 14.0
				if row == 1: limb(Vector2(25, 31), Vector2(15, 29), 3.2, 2.8, ROBE)
				ball(x + 1, 29, 4, 3, ROBE)
				flask(Vector2(x, 23), Vector2(0, -1))
			elif row == 2:
				limb(Vector2(39, 27), Vector2(46, 22), 3.4, 2.8, ROBE)
				flask(Vector2(48, 18), Vector2(0.8, 0.6))
				for i in 7: flat(55 + sin(i + frame) * 0.6, 23 + i * 2.6, 1.3, 1.6, "8cec60" if (i + frame) % 3 else "d8ffa0")
	clip = Rect2i(0, 0, 4096, 4096)
	img.save_png(CHARACTERS + "$Hooded_Vial.png")


## A round flask of something green, its neck pointing this way.
func flask(p: Vector2, neck: Vector2) -> void:
	flat(p.x, p.y, 5.4, 5.4, "1c1014")
	for i in 6: flat(p.x + neck.x * (4 + i), p.y + neck.y * (4 + i), 2.4, 2.4, "1c1014")
	ball(p.x, p.y, 4.4, 4.4, PORRIDGE)
	for i in 5: flat(p.x + neck.x * (4 + i), p.y + neck.y * (4 + i), 1.4, 1.4, "d8f4e8")
	flat(p.x - 1.4, p.y - 1.6, 1.2, 1.2, "ffffff")


## Planks in a stone frame, as tall as the inn's wall. Open, it has swung into the kitchen, which is warm and bright.
func door() -> void:
	const W := Vector2i(48, 64)
	const WOOD := ["3a2014", "5c3620", "7c4c2c", "9a6438", "b88048"]
	sheet_of("$!Kitchen_Door", W, func(_frame: int, row: int) -> void:
		var x0 := int(at.x)
		var y0 := int(at.y)
		for y in range(4, 64):                                                      # the frame
			for x in range(5, 43):
				var edge := x < 11 or x > 36 or y < 12
				if not edge: continue
				var joint := (y % 10 == 3) if (x < 11 or x > 36) and y >= 12 else (x % 9 == 5)
				var shade := 1 if joint else 3 if (x < 8 or y < 7) else 2
				dot(x0 + x, y0 + y, Color(["2c2c38", "4a4a58", "74748a", "9c9cb0"][shade]))
		var leaf: int = [26, 14, 5, 5][row]                                            # how wide the door still looks
		for y in range(12, 64):
			for x in range(11, 37):
				var c := Color("2a1408")
				if x - 11 < leaf:
					var plank := (x - 11) * 26 / leaf
					c = Color(WOOD[0 if plank % 7 == 6 else 3 if plank % 7 == 0 else 2])
					if y in [18, 19, 20, 52, 53, 54]: c = Color("34343e" if y in [20, 54] else "6a6a7a")
					if y < 14: c = c.darkened(0.35)
					if row > 0: c = c.darkened(0.2)
				else:
					var glow := clampf((y - 14) / 50.0, 0.0, 1.0)
					c = Color("6a3416").lerp(Color("f0b050"), glow * 0.8)
					if y > 56: c = Color("a8743c") if (x + y) % 11 else Color("7c4c2c")
				dot(x0 + x, y0 + y, c)
		if row == 0: ball(32, 38, 2.4, 2.4, ["6a4a10", "a87820", "d8a838", "f4d468", "fff4b8"]))
