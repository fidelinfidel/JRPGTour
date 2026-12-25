extends "res://tools/sprites/art_kit.gd"
## Makes the art of the Strength gag, all first drafts:
##   assets/graphics/Characters/  $!Boulder, $!Gym, $!Gym_Statue, $GymLeader
##   assets/graphics/Battlers/    Gym_Bug, Gym_Crono and Gym_Cracen (Gym_Leader is a ready-made picture)
## $!Boulder's frames are the whole gag, row by row: standing (still, leaning left, leaning right); falling over, which
## shows that it is a round cardboard box (tipping, nearly over, up on its base); landed (squashed, still, still); and Crono in the
## box (ears, looking out, ears).
##
## Run: Godot --headless --path . --script res://tools/sprites/gym_assets.gd
## then: Godot --headless --path . --import

const STONE := ["34301c", "5c5630", "888048", "b0a868", "d4d094"]
const CARD := ["5c3c1c", "8c6030", "b88848", "d0a464", "e4c088"]
const DARK := ["181018", "181018", "181018", "181018", "181018"]

var crono: Image


func _init() -> void:
	crono = Image.load_from_file(ProjectSettings.globalize_path(CHARACTERS + "$Crono.png"))
	crono.convert(Image.FORMAT_RGBA8)
	boulder()
	gym()
	statue()
	leader_walking()
	battler("Gym_Bug", Vector2i(56, 56), bug, 1.0)
	battler("Gym_Crono", Vector2i(64, 56), func(_step: int, _facing: int) -> void: back("$Crono.png"), 1.0)
	battler("Gym_Cracen", Vector2i(64, 56), func(_step: int, _facing: int) -> void: back("$Cracen.png", 2), 1.0)
	quit()


func box(x: float, y: float, w: float, h: float, color: String) -> void:
	for j in int(h):
		for i in int(w): dot(int(at.x + x) + i, int(at.y + y) + j, Color(color))


func boulder() -> void:
	const CELL := 48
	# The boulder on its own, to lean and flatten.
	start(Vector2i(CELL, CELL))
	at = Vector2.ZERO
	ball(24, 32, 15, 14.5, STONE)
	var rng := RandomNumberGenerator.new()
	rng.seed = 4
	for i in 46:                                                                   # pits, each with a lit edge
		var p := Vector2i(rng.randi_range(10, 38), rng.randi_range(18, 45))
		if Vector2(p - Vector2i(24, 32)).length() > 13: continue
		img.set_pixelv(p, Color(STONE[0])); img.set_pixelv(p + Vector2i.RIGHT, Color(STONE[1])); img.set_pixelv(p + Vector2i.DOWN, Color(STONE[4]))
	outline(Rect2i(0, 0, CELL, CELL))
	var rock := img
	start(Vector2i(CELL * 3, CELL * 4))
	for frame in 3:                                                                # row 0: standing, leaning
		var lean: float = [0.0, -0.16, 0.16][frame]
		for y in CELL:
			for x in CELL:
				var from := Vector2i(roundi(x + (y - 46) * lean), y)
				if from.x >= 0 and from.x < CELL and rock.get_pixelv(from).a > 0: dot(frame * CELL + x, y, rock.get_pixelv(from))
	# It's a round cardboard box without a lid, lying on its side with its base painted like a rock.
	for frame in 3:                                                                # row 1: over it goes, base down
		if frame == 2: continue
		var turn: float = [0.55, 1.1][frame]
		var tall := cos(turn)
		var deep := sin(turn) * 21
		var front := 46 - 15 * tall
		at = Vector2(frame * CELL, CELL)
		for y in CELL:
			for x in CELL:
				var side := (x - 24) / 15.5
				if absf(side) > 1: continue
				var round_by := sqrt(1 - side * side) * 15 * tall
				if y <= front + round_by and y >= front - deep - round_by:
					dot(frame * CELL + x, CELL + y, Color(CARD[3 if side < -0.3 else 2 if side < 0.5 else 1]))
				var from := roundi(32 + (y - front) / tall)
				if from >= 0 and from < CELL and rock.get_pixel(x, from).a > 0: dot(frame * CELL + x, CELL + y, rock.get_pixel(x, from).darkened(0.12 * frame))
		outline(Rect2i(Vector2i(at), Vector2i(CELL, CELL)))
	at = Vector2(2 * CELL, CELL)
	round_box(0, 3); outline(Rect2i(Vector2i(at), Vector2i(CELL, CELL)))
	for frame in 3:                                                                # row 2: it lands on its base, open end up
		at = Vector2(frame * CELL, CELL * 2)
		round_box(0, [-3, 0, 0][frame])
		outline(Rect2i(Vector2i(at), Vector2i(CELL, CELL)))
	for frame in 3:                                                                # row 3: if it fits
		at = Vector2(frame * CELL, CELL * 3)
		round_box(1 if frame != 1 else 2, 0)
		outline(Rect2i(Vector2i(at), Vector2i(CELL, CELL)))
	img.save_png(CHARACTERS + "$!Boulder.png")


## After the reference hat box, without its lid. stretch makes it taller or squashes it as it lands.
func round_box(cat: int, stretch: int) -> void:
	const R := 17.0
	var rim := 28 - stretch
	flat(24, rim, R, 6, CARD[4]); flat(24, rim, R - 1.5, 4.8, CARD[0]); flat(24, rim + 1.5, R - 3, 3.4, "3c2810")
	if cat > 0:
		# The top of his head, straight from his own sheet.
		var head := crono.get_region(Rect2i(41, 15, 14, 15))
		var top := Vector2i(17, 17 if cat == 2 else 21)
		for y in 15:
			for x in 14:
				if head.get_pixel(x, y).a > 0: dot(int(at.x) + top.x + x, int(at.y) + top.y + y, head.get_pixel(x, y))
	for x in range(7, 42):                                                         # the front, from the near rim down
		var side := (x + 0.5 - 24) / R
		if absf(side) >= 1: continue
		var drop := sqrt(1 - side * side)
		var top := int(rim + 6 * drop)
		var bottom := int(41 + 5 * drop)
		for y in range(top, bottom + 1):
			var shade := 3 if side < -0.35 else 2 if side < 0.5 else 1
			if absf(side + 0.35) < 0.06 or absf(side - 0.5) < 0.06: shade -= (x + y) % 2 if shade > 1 else 0
			dot(int(at.x) + x, int(at.y) + y, Color(CARD[4] if y == top else CARD[1] if y == bottom else CARD[shade]))


## A filled shape. The gym's are measured on a 206 x 198 drawing and shrunk to fit.
func poly(points: Array, color: String, k := 0.46) -> void:
	var shape := PackedVector2Array()
	for p in points: shape.append(Vector2(p[0], p[1]) * k)
	var low := shape[0]; var high := shape[0]
	for p in shape: low = low.min(p); high = high.max(p)
	for y in range(floori(low.y), ceili(high.y) + 1):
		for x in range(floori(low.x), ceili(high.x) + 1):
			if Geometry2D.is_point_in_polygon(Vector2(x + 0.5, y + 0.5), shape): dot(int(at.x) + x, int(at.y) + y, Color(color))


## A pane of glass with light running across it, in a dark frame.
func glass(x: float, y: float, w: float, h: float) -> void:
	poly([[x - 3, y - 3], [x + w + 3, y - 3], [x + w + 3, y + h + 3], [x - 3, y + h + 3]], "6c3008")
	poly([[x, y], [x + w, y], [x + w, y + h], [x, y + h]], "58a4c4")
	for i in range(-1, 5):
		var a := y + i * 30.0
		for band: Array in [[0.0, 7.0, "8cc8dc"], [11.0, 3.0, "b8e4ec"]]:
			var pts := []
			for p: Array in [[x, a + w * 0.7 + band[0]], [x + w, a + band[0]], [x + w, a + band[0] + band[1]], [x, a + w * 0.7 + band[0] + band[1]]]:
				pts.append([p[0], clampf(p[1], y, y + h)])
			if pts[0][1] > pts[3][1] - 1 and pts[1][1] > pts[2][1] - 1: continue
			poly(pts, band[2])


## After the reference picture: three tall panes in an orange front, a band of glass, and an awning over the door.
func gym() -> void:
	var cell := Vector2i(96, 96)
	start(Vector2i(cell.x * 3, cell.y * 4))
	for row in 4:
		for frame in 3:
			at = Vector2(frame * cell.x, row * cell.y + 3)
			poly([[8, 140], [198, 140], [198, 186], [186, 198], [20, 198], [8, 186]], "b4c8bc")          # the walls
			poly([[8, 180], [198, 180], [198, 186], [186, 198], [20, 198], [8, 186]], "7c9488")
			poly([[14, 118], [192, 118], [192, 146], [14, 146]], "dce8dc")
			poly([[4, 146], [30, 130], [176, 130], [202, 146], [202, 154], [4, 154]], "3c4450")          # the glass band
			poly([[8, 145], [32, 132], [174, 132], [198, 145], [198, 149], [8, 149]], "58a4c4")
			for i in 6: poly([[22 + i * 30, 147], [32 + i * 30, 133], [38 + i * 30, 133], [28 + i * 30, 147]], "a4dce8")
			for px in [16, 180]: poly([[px, 152], [px + 10, 152], [px + 10, 188], [px, 188]], "3c4450")
			for side in [0, 1]:                                                                         # the wings
				var m := func(p: Array) -> Array: return [206 - p[0], p[1]] if side else p
				poly([[0, 42], [16, 26], [50, 26], [56, 20], [56, 122], [44, 118], [12, 138], [0, 130]].map(m), "a8541c" if side else "d06c1c")
				poly([[4, 44], [18, 30], [22, 30], [22, 124], [12, 132], [4, 128]].map(m), "c0601c" if side else "f89030")
			poly([[50, 18], [68, 0], [138, 0], [156, 18], [156, 112], [138, 122], [68, 122], [50, 112]], "d06c1c") # the middle
			poly([[50, 18], [68, 0], [72, 0], [72, 122], [68, 122], [50, 112]], "f89030")
			poly([[134, 0], [138, 0], [156, 18], [156, 112], [138, 122], [134, 122]], "a8541c")
			poly([[68, 0], [138, 0], [142, 4], [64, 4]], "ffb868")
			glass(78, 12, 50, 72); glass(29, 34, 15, 70); glass(162, 34, 15, 70)
			poly([[76, 92], [84, 80], [122, 80], [130, 92], [130, 136], [122, 142], [84, 142], [76, 136]], "6c3008") # the emblem
			poly([[79, 93], [86, 83], [120, 83], [127, 93], [127, 134], [120, 138], [86, 138], [79, 134]], "d06c1c")
			poly([[79, 93], [86, 83], [120, 83], [127, 93]], "f89030")
			poly([[60, 154], [68, 146], [138, 146], [146, 154], [146, 168], [138, 174], [68, 174], [60, 168]], "6c3008") # the awning
			poly([[63, 155], [70, 149], [136, 149], [143, 155], [143, 166], [136, 171], [70, 171], [63, 166]], "d06c1c")
			poly([[63, 155], [70, 149], [136, 149], [143, 155]], "f89030")
			poly([[78, 174], [128, 174], [128, 198], [78, 198]], "3c4450")                                # the door
			poly([[84, 176], [101, 176], [101, 198], [84, 198]], "58a4c4"); poly([[105, 176], [122, 176], [122, 198], [105, 198]], "58a4c4")
			poly([[86, 176], [92, 176], [92, 198], [86, 198]], "b8e4ec"); poly([[107, 176], [113, 176], [113, 198], [107, 198]], "b8e4ec")
			box(43, 47, 9, 9, "f8f4e8"); box(44, 46, 7, 11, "f8f4e8"); box(47, 47, 1, 10, "6c3008"); box(43, 50, 9, 1, "6c3008") # a bug on it
			for p in [[42, 45], [52, 45], [41, 49], [53, 49], [41, 52], [53, 52], [42, 56], [52, 56]]: box(p[0], p[1], 1, 1, "f8f4e8")
			outline(Rect2i(Vector2i(at) - Vector2i(0, 3), cell))
	img.save_png(CHARACTERS + "$!Gym.png")


func statue() -> void:
	var cell := Vector2i(32, 56)
	const GREY := ["383848", "606074", "8c8ca0", "b8b8c8", "e4e4f0"]
	start(Vector2i(cell.x * 3, cell.y * 4))
	for row in 4:
		for frame in 3:
			at = Vector2(frame * cell.x, row * cell.y)
			box(3, 40, 26, 14, GREY[2]); box(3, 40, 26, 2, GREY[4]); box(3, 52, 26, 2, GREY[0]); box(9, 45, 14, 5, "d8b040")
			for side: float in [-1.0, 1.0]:
				for i in 3: limb(Vector2(16 + side * 7, 26 + i * 5), Vector2(16 + side * 13, 23 + i * 7), 1.6, 1.2, GREY)
				limb(Vector2(16 + side * 3, 11), Vector2(16 + side * 9, 3), 1.2, 0.8, GREY)
			ball(16, 29, 9, 11, GREY); ball(16, 15, 7, 6, GREY)
			box(16, 20, 1, 19, GREY[0])
			outline(Rect2i(Vector2i(at), cell))
	img.save_png(CHARACTERS + "$!Gym_Statue.png")


## The leader on the map: a stock townsman in a ninja's colours, until he has a sheet of his own.
func leader_walking() -> void:
	var sheet := Image.load_from_file(ProjectSettings.globalize_path(CHARACTERS + "Actor4.png"))
	sheet.convert(Image.FORMAT_RGBA8)
	img = sheet.get_region(Rect2i(0, 0, 96, 128))
	for y in 128:
		for x in 96:
			var c := img.get_pixel(x, y)
			if c.a == 0: continue
			if c.h > 0.5 and c.h < 0.75 and c.s > 0.3: c = Color.from_hsv(0.78, 0.45, c.v * 0.62, c.a)
			elif c.s < 0.3 and y % 32 < 18: c = Color.from_hsv(0.72, 0.25, c.v * 0.42, c.a)
			elif c.s < 0.3: c = Color.from_hsv(0.78, 0.3, c.v * 0.5, c.a)
			img.set_pixel(x, y, c)
	img.save_png(CHARACTERS + "$GymLeader.png")


# ---- the battle's pictures

## After the reference moth: broad teal wings with rings, cream ones under them, a white furry body.
func bug(_step: int, _facing: int) -> void:
	at = Vector2.ZERO
	for left in [true, false]:
		var m := func(p: Array) -> Array: return [p[0], p[1]] if left else [56 - p[0], p[1]]
		poly([[27, 30], [14, 38], [12, 46], [16, 52], [22, 52], [27, 44]].map(m), "f8e8b0", 1.0)       # under wing
		poly([[12, 46], [16, 52], [22, 52], [25, 47], [20, 48], [15, 44]].map(m), "f8f8f8", 1.0)
		for p in [[15, 48], [19, 50], [23, 48]]: flat(m.call(p)[0], p[1], 1.2, 1.2, "187080")
		poly([[27, 19], [20, 14], [8, 17], [0, 24], [4, 33], [10, 42], [18, 38], [27, 32]].map(m), "187888", 1.0) # upper wing
		poly([[26, 19], [20, 15], [9, 18], [3, 23], [12, 20], [20, 18]].map(m), "48b0b8", 1.0)
		for ring in [[6.5, "0c4858"], [5.2, "2890a0"], [3.4, "0c4858"], [2.2, "68c8c8"]]: flat(m.call([16, 0])[0], 27, ring[0], ring[0] * 0.9, ring[1])
		for p in [[3, 26], [5, 31], [8, 36], [11, 39], [15, 37], [19, 35], [23, 32]]: flat(m.call(p)[0], p[1], 0.9, 0.9, "e8f8f8")
		limb(Vector2(m.call([26, 0])[0], 12), Vector2(m.call([20, 0])[0], 3), 0.8, 0.8, DARK)          # feelers, feathered
		for p in [[24, 6], [21, 8], [18, 5]]: flat(m.call(p)[0], p[1], 1.0, 0.7, "181018")
	ball(28, 35, 4.5, 11, WHITE)
	ball(28, 22, 6.5, 7, WHITE)
	ball(28, 14, 5, 4.5, WHITE)
	for side: float in [-1.0, 1.0]: flat(28 + side * 3, 14, 1.5, 1.8, "181018")


## From behind: the up-facing picture on their own sheet, two or three times the size, the way the
## old games blew up their back views. What doesn't fit is under the text box.
func back(sheet: String, k := 3) -> void:
	var all := Image.load_from_file(ProjectSettings.globalize_path(CHARACTERS + sheet))
	all.convert(Image.FORMAT_RGBA8)
	var cell := all.get_size() / Vector2i(3, 4)
	var small := all.get_region(Rect2i(cell * Vector2i(1, 3), cell))
	small = small.get_region(small.get_used_rect())
	var w := small.get_width(); var h := small.get_height()
	var edge := (64 - w * k) / 2
	var pick := func(x: int, y: int) -> Color:
		return small.get_pixel(x, y) if x >= 0 and y >= 0 and x < w and y < h else Color.TRANSPARENT
	for y in h:
		for x in w:
			var c: Color = pick.call(x, y)
			var up: Color = pick.call(x, y - 1); var down: Color = pick.call(x, y + 1)
			var left: Color = pick.call(x - 1, y); var right: Color = pick.call(x + 1, y)
			for j in k:
				for i in k:
					var color := c
					if k == 3 and i != 1 and j != 1:                                                # a corner: smooth the stair
						var side := left if i == 0 else right
						var over := up if j == 0 else down
						if side == over and (right if i == 0 else left) != side and (down if j == 0 else up) != over: color = side
					if color.a > 0: dot(edge + x * k + i, y * k + j + 1, color)
