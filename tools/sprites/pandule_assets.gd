extends "res://tools/sprites/art_kit.gd"
## The art of dungeon 3's hallucination: Ephemeral Fantasia's island, Pandule (dialogue/pandule.dialogue), after the game as
## it looks in Cracen's stream of it.
##   $Mouse, $Rummy      its hero, with the talking guitar Pattimo on his back, and the royal guard who meets him
##   $!Lying_NAME        the party, waking up on the dock
## The ship, tent and crates are drawn by tools/tiles/angled/Harbour.cs, from the raised angle.
##   $Cracen_Guitar      Cracen with Pattimo in his hands: down and left between strums, right and up strumming
##   Pictures/BGG_Laugh_1 and _2   the hooded figure, laughing, over the swirl
## The people are painted over the game's own walking sprites, so run it again when one of those changes.
##
## Run: Godot --headless --path . --script res://tools/sprites/pandule_assets.gd    then: Godot --headless --path . --import

const HAIR := ["5c1c08", "a03c10", "d86818", "f49430", "ffc868"]
const BLUE := ["141c40", "20346c", "2c50a0", "4474c8", "7ca4e8"]
const ARMOR := ["701c08", "b43c14", "e86424", "f89048", "ffc890"]
const PALE := ["605868", "a098a8", "d4ccd4", "f0ecf0", "ffffff"]
const PATTIMO := ["30060a", "6c1016", "a81c20", "d43c34", "f48070"]
const NECK := ["3c2414", "6c4828", "a07c48", "ccac70", "ecd8a4"]
const ROBE := ["0c0a18", "1c1630", "2c2348", "3f3462", "54487e"]


func _init() -> void:
	mouse()
	rummy()
	for who in ["Cracen", "Crono", "MisterJRPG", "ManaDryad", "Deformed"]: lying(who)
	with_guitar()
	laugh()
	quit()


func sheet_of(who: String) -> Image:
	var i := Image.load_from_file(ProjectSettings.globalize_path(CHARACTERS + "$%s.png" % who))
	i.convert(Image.FORMAT_RGBA8)
	return i


func tone(c: Color, ramp: Array, gain := 1.15) -> Color:
	return Color(ramp[clampi(int(c.get_luminance() * gain * 5), 0, 4)])


## Paints every pixel of a sheet again: how gets the colour, and the place inside its 32 by 32 cell.
func repaint(i: Image, how: Callable) -> void:
	for y in i.get_height():
		for x in i.get_width():
			var c := i.get_pixel(x, y)
			if c.a > 0.5 and c.get_luminance() > 0.1: i.set_pixel(x, y, how.call(c, x % 32, y % 32, y / 32))


static func skin(c: Color) -> bool: return c.h < 0.11 and c.s > 0.22 and c.v > 0.72


func mouse() -> void:
	img = sheet_of("Deformed")
	repaint(img, func(c: Color, _x: int, y: int, _row: int) -> Color:
		if y < 19 and c.v < 0.55 and c.h < 0.15: return tone(c, HAIR, 2.6)
		if skin(c): return c
		return tone(c, BLUE, 0.95) if y < 27 else tone(c, ROBE, 1.2))
	s = 1.0
	for row in 4:
		for frame in 3:
			var o := Vector2i(frame * 32, row * 32)
			at = Vector2(o); clip = Rect2i(o, Vector2i(32, 32))
			# Pattimo hangs across his back, neck down, as in the game.
			if row == 3:
				guitar(Vector2(12, 15), Vector2(22, 29), 5)
			elif row == 0:
				guitar(Vector2(25, 12), Vector2(25, 13), 3)
			else:
				var back := 23 if row == 1 else 8
				guitar(Vector2(back, 17), Vector2(back + (3 if row == 1 else -3), 29), 3.6)
	clip = Rect2i(0, 0, 4096, 4096)
	img.save_png(CHARACTERS + "$Mouse.png")


## Pattimo: a red shield of a body with an eye in it, and a pale neck that ends in three pegs.
func guitar(body: Vector2, head: Vector2, size: float) -> void:
	if body.distance_to(head) > 3:
		limb(body, head, size * 0.34, size * 0.3, NECK)
		var along := (head - body).normalized()
		for turn: float in [-0.7, 0.0, 0.7]: limb(head, head + along.rotated(turn) * size * 0.7, size * 0.18, size * 0.24, PATTIMO)
	flat(body.x, body.y, size + 1, size + 1, "1c1014")
	ball(body.x, body.y, size, size, PATTIMO)
	flat(body.x, body.y, size * 0.45, size * 0.45, "e8c040")
	flat(body.x, body.y, size * 0.22, size * 0.22, "1c1014")


func rummy() -> void:
	img = sheet_of("ManaDryad")
	repaint(img, func(c: Color, x: int, y: int, row: int) -> Color:
		if c.h < 0.13 and c.s > 0.03 and c.v > 0.6: return c.darkened(0.03).lerp(Color("f4c8a0"), 0.35)                # her face and hands
		if row == 0 and x > 9 and x < 22 and y > 10 and y < 19 and c.v < 0.7: return c                                 # her eyes
		if c.s < 0.3 and c.v > 0.45: return Color(HAIR[clampi(int((c.get_luminance() - 0.55) * 9), 1, 4)])
		if c.h > 0.6 and c.h < 0.95: return tone(c, ARMOR, 1.5) if y < 22 or y > 26 or row == 3 else tone(c, PALE, 1.9)
		return c)
	img.save_png(CHARACTERS + "$Rummy.png")


## Flat on their back: the picture of them from the front, on its side. The same in every cell but for a breath.
func lying(who: String) -> void:
	var front := sheet_of(who).get_region(Rect2i(32, 0, 32, 32))
	front.rotate_90(CLOCKWISE)
	start(Vector2i(96, 128))
	for row in 4:
		for frame in 3: img.blit_rect(front, Rect2i(0, 0, 32, 32), Vector2i(frame * 32, row * 32))
	img.save_png(CHARACTERS + "$!Lying_%s.png" % who)


func with_guitar() -> void:
	var body := sheet_of("Cracen").get_region(Rect2i(32, 0, 32, 32))
	start(Vector2i(48 * 3, 40 * 4))
	s = 1.0
	for row in 4:
		for frame in 3:
			var o := Vector2i(frame * 48, row * 40)
			var strum := row >= 2
			img.blit_rect(body, Rect2i(0, 0, 32, 32), o + Vector2i(8, 7 if strum else 8))
			at = Vector2(o); clip = Rect2i(o, Vector2i(48, 40))
			guitar(Vector2(20, 32), Vector2(38, 21 if strum else 23), 5.4)
			ball(20 + (3 if strum else -1), 31 + (3 if strum else -1), 2.2, 2, ["7c4c34", "b87c58", "e0a880", "f4c8a0", "ffe4c4"])
			ball(33, 25, 2, 2, ["7c4c34", "b87c58", "e0a880", "f4c8a0", "ffe4c4"])
	clip = Rect2i(0, 0, 4096, 4096)
	img.save_png(CHARACTERS + "$Cracen_Guitar.png")


## From the chest up. What is under the hood stays out of sight but for two eyes shut with glee, and teeth.
func laugh() -> void:
	for open in 2:
		start(Vector2i(144, 128))
		s = 1.0
		at = Vector2(0, open * -3)
		clip = Rect2i(0, 0, 144, 128)
		ball(72, 122, 66, 38, ROBE)
		ball(20, 112, 22, 26, ROBE); ball(124, 112, 22, 26, ROBE)
		ball(72, 58, 46, 52, ROBE)
		flat(72, 66, 34, 38, "0c0a18")
		flat(72, 67, 31, 35, "050308")
		for side: int in [-1, 1]:
			for i in 13:                                                                       # ^ ^
				var x := 72 + side * 15 + i - 6
				flat(x, 56 + absf(i - 6) * 0.75 - 2, 1.6, 1.9, "c8a0ff")
				flat(x, 56 + absf(i - 6) * 0.75 - 2.4, 0.8, 0.9, "ffffff")
		var gape := 13.0 if open else 5.0
		for x in range(-20, 21):
			var bend := x * x / 34.0
			var tall := gape * (1 - pow(absf(x) / 21.0, 2.2))
			for y in range(int(-tall * 0.4 - 1), int(tall + 1)):
				var tooth := y < -tall * 0.4 + 5 - absi((x + 60) % 6 - 3) or y > tall - 4 + absi((x + 63) % 6 - 3)
				dot(int(at.x) + 72 + x, int(at.y) + 82 + y - int(bend * 0.8), Color("e8dcff") if tooth else Color("58184c"))
		outline(Rect2i(0, 0, 144, 128))
		img.save_png("res://assets/graphics/Pictures/BGG_Laugh_%d.png" % (open + 1))
