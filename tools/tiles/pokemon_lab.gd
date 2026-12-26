extends SceneTree
## Draws Professor Yggdrasil's lab in Onett. It belongs to another game: everything is drawn at a Game Boy Advance's size,
## in flat colours with hard outlines, and doubled, so nothing around it matches.
##
##   Godot --headless --path . --script res://tools/tiles/pokemon_lab.gd      then --import, then tools/maps/build_lab.gd
##
## Writes the inside (assets/tilesets/areas/lab_objects.png, resources/tilesets/area_lab.tres, tools/tiles/layout/lab.json),
## the outside (assets/tilesets/areas/lab_outside.png, which Onett's tileset has as source 10) and the sprites $!Lab_Door
## (closed, two steps of sliding, open), $!Lab_Sign and $Yggdrasil, the professor, pixel for pixel from the user's picture.

const S := 16                          # a tile, before doubling
const WIDE := 16
const LINE := Color("404868")
const WHITE := Color("f8f8f8")
const SHADE := Color("c8c8e0")
const DIM := Color("9098b8")
const RED := Color("e04838")
const BALL := [
	"...oooooo...", "..orrrrrro..", ".orrwwrrrro.", "orrwwrrrrrRo", "orrrrrrrrRRo", "orrrroorrRRo",
	"ooooowwooooo", "owwwowwowwso", "owwwwoowwwso", ".owwwwwwsso.", "..owwwssso..", "...oooooo..."]
const LEAF := [                        # the left half: the right is its mirror
	".......o", "......og", "...oo.og", "..oggoog", "..ogGgog", "...oGgGg", ".ooooGgg", "oggGgoGg",
	"ogGgGGog", ".ooGggGo", "..oogGgg", ".oggoGgg", ".ogGgoGg", "..ooooGg", "....ooGG", "......oo",
	"......ob", "......ob", "....oooo", "...owwww", "...oooww", "...owwoo", "...owwww", "...oswww",
	"....osww", "....osww", "....osss", ".....ooo"]

const PROFESSOR := [
	"...cccc...........", "..cdddecccc.......", ".ccedddddddccc....", "cdddddddddddddc...", "ceddddddddddddfc..", "cfeddddddddddffc..",
	".cfdeedgddeeeffc..", ".cfegggdgdgggefc..", "chcigggggggggichc.", "cicihggggggghicic.", "cihehhgigighhehic.", ".chijkcigickjihc..",
	"..hiigggggggiih...", "...higggggggih....", "..chiiggiggiihc...", ".cllhhjiiijhhllc..", "cmllmkmhhhmkmllmc.", "ckkemkknnnkkmekkc.",
	"cleekmknnnkmkeelc.", ".cemkmkoookmkmec..", "..ckknooonkkcc....", "...crccoooooccrc..", "...hrrrcccrrrh....", "...cmmc...cmmc....", "....vv.....vv....."]
const PROFESSOR_COLOURS := {"c": "000000", "d": "afafa6", "e": "6f6f66", "f": "8f8f7d", "g": "f6d0b4", "h": "5e3f3f", "i": "d6a071", "j": "9d7849",
	"k": "e8e8f9", "l": "cfc8d9", "m": "968fb2", "n": "8d5f8a", "o": "b487ba", "r": "7d573b", "v": "28282a"}

var im: Image


func _init() -> void:
	inside()
	outside()
	sprites()
	quit()


# ---- drawing

func r(x: int, y: int, w: int, h: int, c) -> void:
	im.fill_rect(Rect2i(x, y, w, h), Color(c) if c is String else c)


## Filled, with an outline.
func b(x: int, y: int, w: int, h: int, c, line = LINE) -> void:
	r(x, y, w, h, line)
	r(x + 1, y + 1, w - 2, h - 2, c)


func oval(cx: float, cy: float, rx: float, ry: float, c) -> void:
	for y in range(maxi(0, int(cy - ry)), mini(im.get_height(), int(cy + ry) + 1)):
		for x in range(maxi(0, int(cx - rx)), mini(im.get_width(), int(cx + rx) + 1)):
			if pow((x + .5 - cx) / rx, 2) + pow((y + .5 - cy) / ry, 2) <= 1: im.set_pixel(x, y, Color(c) if c is String else c)


func dots(rows: Array, x: int, y: int, key: Dictionary, mirror := false) -> void:
	for j in rows.size():
		var line: String = rows[j]
		if mirror: line += line.reverse()
		for i in line.length():
			if key.has(line[i]): im.set_pixel(x + i, y + j, Color(key[line[i]]))


func ball(x: int, y: int) -> void:
	dots(BALL, x, y, {"o": "303048", "r": "e83830", "R": "a82838", "w": "f8f8f8", "s": "b8b8d0"})


# ---- the inside

func shelf(seed_: int) -> void:
	b(0, 0, 32, 32, WHITE)
	r(1, 11, 30, 1, SHADE)
	r(1, 12, 30, 1, LINE)
	var spines := ["d85858", "58a868", "5878d0", "e8c050", "8868b8", "50a8b8", "f0f0f0", "3858a0"]
	for row in 2:
		var y := 13 + row * 7
		r(2, y, 28, 6, "303058")
		var x := 2
		while x < 29:
			var n := posmod(hash(Vector3i(x, row, seed_)), 97)
			if n % 9 != 0:
				r(x, y + 1 + n % 2, 2, 5 - n % 2, spines[n % 8])
				r(x, y + 2 + n % 2, 1, 1, WHITE)
			x += 2 if n % 4 else 3
		r(1, y + 6, 30, 1, DIM)
	r(1, 27, 30, 4, SHADE)
	r(1, 27, 30, 1, LINE)
	r(1, 13, 1, 18, DIM); r(30, 13, 1, 18, DIM)


func desk(y: int) -> void:
	b(0, y, 32, 7, "e8c878", "786030")
	r(1, y + 4, 30, 2, "c09848")
	r(2, y + 7, 28, 6, "685028")
	b(2, y + 6, 5, 9, "b08840", "786030")
	b(20, y + 6, 11, 8, "c8a050", "786030")
	r(24, y + 9, 3, 1, "786030")


func thing_floor() -> void:                # planks laid slantwise, two tiles square
	r(0, 0, 32, 32, "f0e8f0")
	for y in 32:
		for x in 32:
			if (x - y + 64) % 8 == 0: im.set_pixel(x, y, Color("d8d0e0"))
			elif (x + y) % 32 < 1 and ((x - y + 64) / 8) % 2 == 0: im.set_pixel(x, y, Color("d8d0e0"))
			elif (x + y + 16) % 32 < 1 and ((x - y + 64) / 8) % 2 == 1: im.set_pixel(x, y, Color("d8d0e0"))


func thing_wall() -> void:
	r(0, 0, 48, 32, "d8d8a8")
	r(0, 0, 48, 1, LINE); r(0, 1, 48, 3, WHITE); r(0, 4, 48, 1, "a8a878")
	r(0, 20, 48, 12, "b0a050")
	for x in range(0, 48, 4): r(x, 21, 1, 10, "887838")
	r(0, 20, 48, 1, "e8d888"); r(0, 31, 48, 1, "605028")
	r(0, 0, 1, 32, LINE); r(47, 0, 1, 32, LINE)


func thing_shadow() -> void:
	im.fill_rect(Rect2i(0, 0, 16, 7), Color("40406848"))


func thing_console() -> void:              # a computer the size of a wardrobe, and its printer
	b(0, 1, 17, 31, WHITE)
	r(1, 9, 15, 1, SHADE); b(2, 12, 13, 8, "485878"); r(4, 14, 5, 1, "68e890"); r(4, 16, 8, 1, "68e890"); r(4, 18, 3, 1, "68e890")
	for j in 2:
		for i in 4: r(3 + i * 3, 22 + j * 3, 2, 2, [RED, "5878d0", "e8c050", DIM][(i + j) % 4])
	r(1, 29, 15, 2, SHADE)
	b(17, 8, 15, 24, "e8e8f0")
	r(18, 14, 13, 1, DIM); b(20, 16, 9, 5, "485878"); r(21, 18, 4, 1, "68e890"); b(20, 23, 9, 4, WHITE); r(22, 25, 5, 1, DIM); r(18, 29, 13, 2, SHADE)


func thing_computer() -> void:
	desk(17)
	b(2, 4, 17, 14, WHITE); b(4, 6, 13, 9, "384868"); r(5, 7, 5, 1, "88a8d8"); r(5, 8, 3, 1, "88a8d8")
	b(6, 17, 9, 4, SHADE)
	b(21, 2, 8, 18, WHITE); r(23, 5, 4, 1, LINE); r(23, 7, 4, 1, LINE); r(25, 15, 2, 2, "58c878")


func thing_folders() -> void:              # two fat red binders on a desk
	desk(17)
	for x in [2, 17]:
		b(x, 6, 13, 14, RED, "602028"); r(x + 1, 7, 11, 2, "f88868"); r(x + 9, 9, 3, 10, "a83030"); r(x + 3, 11, 4, 3, WHITE); r(x + 3, 16, 5, 1, "602028")


func thing_charts() -> void:
	for x in [1, 17]:
		dots(["......o......", ".....o.o.....", "....o...o....", "..oo.....oo.."], x + 1, 0, {"o": "786030"})
		b(x, 4, 14, 3, "e8c878", "786030"); b(x + 1, 6, 12, 18, WHITE, DIM); b(x, 23, 14, 3, "e8c878", "786030")
		for j in 6: r(x + 3, 9 + j * 2, 8 - (j * 5) % 4, 1, "a0a8c8" if j else "e08850")


func thing_picture() -> void:
	b(1, 5, 14, 15, "78c0f0", "4878a8")
	r(2, 14, 12, 5, "4890d0"); oval(6, 9, 3, 2, WHITE); oval(9, 10, 3, 1.6, WHITE); r(4, 16, 4, 1, WHITE); r(9, 17, 3, 1, WHITE)


func thing_crates() -> void:
	for y in [0, 16]:
		b(0, y, 15, 9, "a8e0f8"); r(2, y + 2, 5, 1, WHITE); r(2, y + 3, 2, 3, WHITE); r(1, y + 7, 13, 1, "68a8d0")
		b(0, y + 8, 15, 8, "d87050"); r(1, y + 13, 13, 2, "a84838"); r(5, y + 10, 5, 1, WHITE)


func thing_machine() -> void:              # whatever it does, it has a big red dome
	for x in [5, 27]:
		oval(x, 30, 4.5, 9, LINE); oval(x, 30, 3.5, 8, SHADE); oval(x - .5, 28, 2, 5, WHITE)
		oval(x, 42, 5, 4.5, LINE); oval(x, 41.5, 4, 3.5, WHITE)
	oval(16, 32, 13, 12, LINE); oval(16, 32, 12, 11, WHITE); oval(16, 27, 12, 8, "68a8e8"); oval(16, 25, 12, 7, "a8d8f8")
	oval(16, 17, 15, 14, LINE); oval(16, 17, 14, 13, SHADE); oval(16, 15, 14, 11.5, WHITE)
	oval(16, 13.5, 10, 8.5, "a83030"); oval(16, 13, 9, 7.5, RED); oval(15, 11.5, 6.5, 5, "f06848"); oval(12.5, 9.5, 2.4, 1.6, "f8d0c0")
	b(11, 33, 10, 14, SHADE); r(13, 36, 6, 2, LINE); r(13, 40, 2, 2, "58c878"); r(17, 40, 2, 2, "e8c050")


func thing_table() -> void:
	b(0, 5, 48, 21, WHITE); r(2, 8, 44, 13, "70c080"); r(2, 8, 44, 1, "509868")
	r(1, 22, 46, 3, SHADE); r(1, 22, 46, 1, DIM)
	for x in [2, 41]: b(x, 25, 5, 6, DIM)
	for i in 3: ball(3 + i * 15, 7)


func thing_plant() -> void:
	dots(LEAF, 0, 3, {"o": "305048", "g": "58d088", "G": "289860", "b": "785838", "w": "f0e8d8", "s": "b8a898"}, true)


func thing_mat() -> void:
	b(0, 0, 16, 16, "d84838", "802830"); b(2, 2, 12, 12, "d84838", "f8b898")


func inside() -> void:
	# name: across, down, solid rows from the bottom (0: walk on it), the drawing
	var things := {
		"floor": [2, 2, 0, thing_floor], "lab wall": [3, 2, 2, thing_wall], "wall shadow": [1, 1, 0, thing_shadow],
		"shelf": [2, 2, 1, shelf.bind(1)], "shelf B": [2, 2, 1, shelf.bind(2)], "shelf C": [2, 2, 1, shelf.bind(5)],
		"console": [2, 2, 1, thing_console], "computer": [2, 2, 1, thing_computer], "folders": [2, 2, 1, thing_folders],
		"charts": [2, 2, 2, thing_charts], "picture": [1, 2, 2, thing_picture], "crates": [1, 2, 2, thing_crates],
		"machine": [2, 3, 2, thing_machine], "table": [3, 2, 1, thing_table], "plant": [1, 2, 1, thing_plant], "mat": [1, 1, 0, thing_mat],
	}
	var sheet := Image.create_empty(WIDE * S, 6 * S, false, Image.FORMAT_RGBA8)
	var taken := {}
	var tiles := ""
	var layout := []
	for n: String in things:
		var t: Array = things[n]
		var at := Vector2i.ZERO
		while true:
			var free: bool = at.x + t[0] <= WIDE
			for j in t[1]: for i in t[0]: free = free and not taken.has(at + Vector2i(i, j))
			if free: break
			at = at + Vector2i.RIGHT if at.x < WIDE - 1 else Vector2i(0, at.y + 1)
		im = Image.create_empty(t[0] * S, t[1] * S, false, Image.FORMAT_RGBA8)
		t[3].call()
		sheet.blit_rect(im, Rect2i(Vector2i.ZERO, im.get_size()), at * S)
		layout.append(' "%s": [%d, %d, %d, %d]' % [n, at.x, at.y, t[0], t[1]])
		for j in t[1]:
			for i in t[0]:
				var c := at + Vector2i(i, j)
				taken[c] = true
				var solid: bool = j >= t[1] - t[2]
				tiles += "%d:%d/0 = 0\n%d:%d/0/custom_data_0 = %d\n" % [c.x, c.y, c.x, c.y, 15 if solid else 16 if t[2] or n == "wall shadow" else 0]
				if t[2] and not solid: tiles += "%d:%d/0/z_index = 2\n" % [c.x, c.y]
	save(sheet, "res://assets/tilesets/areas/lab_objects.png")
	write("res://tools/tiles/layout/lab.json", "{\n" + ",\n".join(layout) + "\n}\n")
	write("res://resources/tilesets/area_lab.tres", '[gd_resource type="TileSet" load_steps=3 format=3]\n\n[ext_resource type="Texture2D" path="res://assets/tilesets/areas/lab_objects.png" id="1"]\n\n'
		+ '[sub_resource type="TileSetAtlasSource" id="src_1"]\nresource_name = "Lab"\ntexture = ExtResource("1")\ntexture_region_size = Vector2i(32, 32)\n' + tiles
		+ '\n[resource]\ntile_size = Vector2i(32, 32)\ncustom_data_layer_0/name = "rm_flags"\ncustom_data_layer_0/type = 2\nsources/1 = SubResource("src_1")\n')


# ---- the outside: the building, seven tiles by four, then its lawn, nine by five

func outside() -> void:
	var sheet := Image.create_empty(9 * S, 9 * S, false, Image.FORMAT_RGBA8)
	im = Image.create_empty(7 * S, 4 * S, false, Image.FORMAT_RGBA8)
	# the roof
	b(0, 0, 112, 40, "a8b8d0"); r(1, 1, 110, 1, WHITE)
	b(3, 3, 106, 30, "d0d0e8", "585878"); r(4, 4, 104, 3, "787890")
	for x in range(4, 108, 8): r(x, 7, 1, 25, "686888")
	for y in [12, 20, 28]: r(4, y, 104, 1, "686888")
	r(1, 34, 110, 5, "808090"); r(1, 34, 110, 1, WHITE)
	b(80, 8, 23, 22, "a83048", "501830"); r(81, 24, 21, 5, "802840"); b(84, 2, 15, 15, "e87878", "501830"); b(87, 5, 9, 9, "303858", "501830"); r(88, 6, 4, 1, "6878a8")
	# the front
	b(0, 39, 112, 25, "f8e088"); r(1, 40, 110, 1, "c0a058")
	for y in range(42, 58, 3):
		for x in range(3 + (y % 2) * 4, 108, 8): r(x, y, mini(5, 111 - x), 1, "e0b860")
	r(1, 58, 110, 5, "d0d0e0"); r(1, 58, 110, 1, WHITE)
	for x in [15, 31, 80, 96]: oval(x, 46, 5, 5, WHITE); oval(x, 46, 4, 4, LINE); oval(x, 46, 3, 3, "68a0f0"); oval(x - .5, 45, 1.6, 1.2, "c0e0f8")
	for x in [15, 73]:
		b(x + 1, 53, 22, 9, "68a0f0"); r(x + 2, 54, 20, 2, "4878c8"); r(x + 11, 53, 2, 9, LINE); r(x + 2, 59, 9, 2, "b0d8f8"); r(x + 13, 59, 8, 2, "b0d8f8")
		b(x, 50, 24, 4, "e06058", "702838")
	r(46, 44, 20, 19, LINE); r(47, 45, 18, 18, "106840"); r(48, 47, 16, 17, "203048")    # the doorway, dark behind the door
	sheet.blit_rect(im, Rect2i(0, 0, 112, 64), Vector2i.ZERO)
	im = Image.create_empty(9 * S, 5 * S, false, Image.FORMAT_RGBA8)
	for y in 80:
		for x in 144:
			var edge := mini(mini(x, 143 - x), mini(y + 3, 79 - y))
			if edge < 3 and edge <= posmod(hash(Vector2i(x / 3, y / 3)), 4): continue       # it stops as abruptly as it starts
			im.set_pixel(x, y, Color("a0e8b0") if (x / 2 + y) % 4 or (x + y * 3) % 5 else Color("78d098"))
	for x in range(18, 128, 5): oval(x, 65, 4, 2, "58b880")                                # its shadow
	for p in [Vector2i(5, 66), Vector2i(132, 40), Vector2i(134, 68), Vector2i(4, 22), Vector2i(98, 69), Vector2i(40, 69)]:
		dots([".rr.rr.", "rrrrrrr", ".rryrr.", "rrrrrrr", ".rr.rr."], p.x, p.y, {"r": "f05848", "y": "f8e068"})
	r(64, 64, 16, 16, "f0e0b0"); r(64, 64, 1, 16, "d0b878"); r(79, 64, 1, 16, "d0b878")  # a step of path to the door
	for p in [Vector2i(68, 68), Vector2i(74, 72), Vector2i(69, 76)]: r(p.x, p.y, 2, 1, "d0b878")
	sheet.blit_rect(im, Rect2i(0, 0, 144, 80), Vector2i(0, 4 * S))
	save(sheet, "res://assets/tilesets/areas/lab_outside.png")


func sprites() -> void:
	# The door slides aside. A row for each way it "faces": down closed, left and right on the way, up open.
	var sheet := Image.create_empty(3 * S, 4 * 2 * S, false, Image.FORMAT_RGBA8)
	for row in 4:
		im = Image.create_empty(S, 2 * S, false, Image.FORMAT_RGBA8)
		r(0, 15, 16, 17, "203048"); r(0, 28, 16, 4, "f0e8f0")
		var w: int = [8, 5, 3, 0][row]
		if w:
			b(0, 15, w, 17, "20b060", "106840"); b(16 - w, 15, w, 17, "20b060", "106840")
			if row == 0:
				b(2, 18, 12, 8, "78b0f8", "106840"); r(3, 19, 5, 1, WHITE); r(3, 20, 2, 2, "c0e0f8"); r(8, 18, 1, 8, "106840"); r(7, 28, 2, 2, "e8f8e8")
		for c in 3: sheet.blit_rect(im, Rect2i(0, 0, S, 2 * S), Vector2i(c * S, row * 2 * S))
	save(sheet, "res://assets/graphics/Characters/$!Lab_Door.png")
	sheet = Image.create_empty(3 * S, 4 * S, false, Image.FORMAT_RGBA8)
	im = Image.create_empty(S, S, false, Image.FORMAT_RGBA8)
	r(3, 11, 2, 5, LINE); r(11, 11, 2, 5, LINE); b(0, 1, 16, 11, WHITE); r(1, 9, 14, 2, SHADE); r(3, 4, 10, 1, DIM); r(3, 6, 7, 1, DIM)
	for j in 4: for c in 3: sheet.blit_rect(im, Rect2i(0, 0, S, S), Vector2i(c, j) * S)
	save(sheet, "res://assets/graphics/Characters/$!Lab_Sign.png")
	# There is one picture of him, so he always faces the front.
	sheet = Image.create_empty(3 * 24, 4 * 32, false, Image.FORMAT_RGBA8)
	im = Image.create_empty(24, 32, false, Image.FORMAT_RGBA8)
	dots(PROFESSOR, 3, 7, PROFESSOR_COLOURS)
	# Walking, he bobs down a pixel and lifts one foot, then the other.
	var steps := [im.duplicate(), im, im.duplicate()]
	for c in [0, 2]:
		steps[c].fill(Color(0, 0, 0, 0))
		steps[c].blit_rect(im, Rect2i(0, 0, 24, 30), Vector2i(0, 1))
		steps[c].blit_rect(im, Rect2i(0 if c else 12, 30, 12, 2), Vector2i(0 if c else 12, 30))
	for j in 4: for c in 3: sheet.blit_rect(steps[c], Rect2i(0, 0, 24, 32), Vector2i(c * 24, j * 32))
	save(sheet, "res://assets/graphics/Characters/$Yggdrasil.png")


func save(sheet: Image, path: String) -> void:
	sheet.resize(sheet.get_width() * 2, sheet.get_height() * 2, Image.INTERPOLATE_NEAREST)
	sheet.save_png(ProjectSettings.globalize_path(path))


func write(path: String, text: String) -> void:
	FileAccess.open(path, FileAccess.WRITE).store_string(text)
