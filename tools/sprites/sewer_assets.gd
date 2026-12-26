extends "res://tools/sprites/art_kit.gd"
## Makes the sewers' (dungeon 2) own art, all first drafts:
##   assets/graphics/Battlers/    Sukamon, Numemon, and the four poops Digimon World 2 digivolves through:
##                                 Poop_Small (Rookie), Poop_Large (Champion), Poop_Metal (Ultimate), Poop_Mega
##   assets/graphics/Characters/  $Sukamon, $Numemon, $!Sewer_Boss, $!Sewer_Litter, $!Sewer_Lever, $!Sewer_Feather, $2B
## $!Sewer_Litter's rows are Crono burying the boss: down is the poop, left and right half buried, up the finished mound.
## $!Sewer_Lever's rows: down is up, left is pulled.
## Sukamon and Numemon are made from ready-made pictures, art/sprites/*_picture.png.
##
## Run: Godot --headless --path . --script res://tools/sprites/sewer_assets.gd
## then: Godot --headless --path . --import


func _init() -> void:
	from_picture("Sukamon", 118, no_sukamon_face, 40, [Vector2i(72, 148), Vector2i(241, 137), Vector2i(201, 88)])
	from_picture("Numemon", 132, no_numemon_face)
	battler("Poop_Small", Vector2i(110, 104), boss_small, 1.0)
	battler("Poop_Large", Vector2i(190, 164), boss_large, 1.0)
	battler("Poop_Metal", Vector2i(206, 170), boss_metal, 1.0)
	battler("Poop_Mega", Vector2i(240, 200), boss_mega, 1.0)
	walker("$!Sewer_Boss", 96, boss_large, Vector2(190, 164))
	litter()
	lever()
	feather()
	two_b()
	quit()


# ---- monsters. step: -1, 0 or 1 while walking; facing: 2 down, 4 left, 6 right, 8 up (no face)

func look(facing: int) -> float:
	return -9.0 if facing == 4 else 9.0 if facing == 6 else 0.0


func eye(x: float, y: float, r: float, facing: int) -> void:
	ball(x, y, r, r * 1.1, WHITE)
	flat(x + signf(look(facing)) * r * 0.4, y + r * 0.15, r * 0.42, r * 0.5, "1c1014")


## Cut out of the picture, then shrunk: once for battle (this tall), once for the map. The pictures look right, so left is
## mirrored. no_face paints over the face, for the back. gaps are places in the picture where white shows through it.
func from_picture(file: String, tall: int, no_face: Callable, cell := 32, gaps: Array[Vector2i] = []) -> void:
	var art := Image.load_from_file(ProjectSettings.globalize_path("res://art/sprites/%s_picture.png" % file))
	art.convert(Image.FORMAT_RGBA8)
	var todo := gaps.duplicate()                                                 # the white around it, not the teeth and eyes
	for i in art.get_width(): todo.append_array([Vector2i(i, 0), Vector2i(i, art.get_height() - 1)])
	for i in art.get_height(): todo.append_array([Vector2i(0, i), Vector2i(art.get_width() - 1, i)])
	while not todo.is_empty():
		var p: Vector2i = todo.pop_back()
		if not Rect2i(Vector2i.ZERO, art.get_size()).has_point(p): continue
		var c := art.get_pixelv(p)
		if c.a == 0 or minf(c.r, minf(c.g, c.b)) < 0.72: continue
		art.set_pixelv(p, Color.TRANSPARENT)
		for d: Vector2i in [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]: todo.append(p + d)
	art = art.get_region(art.get_used_rect())
	var big := shrink(art, tall)
	big.save_png(BATTLERS + file + ".png")
	var behind := art.duplicate() as Image                                          # from behind: no face
	no_face.call(behind)
	behind.flip_x()
	start(Vector2i(cell * 3, cell * 4))
	for row in 4:
		for frame in 3:
			var most := minf(30, (cell - 1.0) * art.get_height() / art.get_width())             # it squashes as it crawls
			var small := shrink(behind if row == 3 else art, roundi(most if frame == 1 else most - 2))
			if row == 1: small.flip_x()
			var corner := Vector2i(frame * cell, row * cell)
			img.blend_rect(small, Rect2i(Vector2i.ZERO, small.get_size()), corner + Vector2i((cell - small.get_width()) / 2 + frame - 1, cell - 1 - small.get_height()))
			outline(Rect2i(corner, Vector2i(cell, cell)))
	img.save_png(CHARACTERS + "$" + file + ".png")


func no_numemon_face(art: Image) -> void:
	for y in art.get_height():
		for x in art.get_width():
			var c := art.get_pixel(x, y)
			if c.a == 0: continue
			var down := y / float(art.get_height())
			if down < 0.24: art.set_pixel(x, y, Color("dcdce8").darkened(down * 0.8))
			elif down > 0.34 and not (c.h > 0.2 and c.h < 0.36 and c.s > 0.4 and c.v > 0.35): art.set_pixel(x, y, Color("8cd838").darkened(down * 0.45))


func no_sukamon_face(art: Image) -> void:
	for y in range(int(art.get_height() * 0.33), art.get_height()):
		for x in range(int(art.get_width() * 0.25), int(art.get_width() * 0.74)):
			var c := art.get_pixel(x, y)
			if c.a > 0 and not (c.h > 0.12 and c.h < 0.18 and c.s > 0.5 and c.v > 0.6): art.set_pixel(x, y, Color("ecd428").darkened(y / float(art.get_height()) * 0.35))


## A picture made this tall, with hard edges like the rest of the art.
func shrink(art: Image, tall: int) -> Image:
	var small := art.duplicate() as Image
	small.resize(roundi(art.get_width() * tall / float(art.get_height())), tall, Image.INTERPOLATE_LANCZOS)
	for y in small.get_height():
		for x in small.get_width():
			var c := small.get_pixel(x, y)
			small.set_pixel(x, y, Color(c, 1.0) if c.a > 0.5 else Color.TRANSPARENT)
	for y in tall if tall > 32 else 0:  # the white it was cut from leaves a pale edge
		for x in small.get_width():
			var c := small.get_pixel(x, y)
			if c.a == 0 or c.s > 0.35: continue
			for d: Vector2i in [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]:
				var n := Vector2i(x, y) + d
				if not Rect2i(Vector2i.ZERO, small.get_size()).has_point(n) or small.get_pixelv(n).a == 0: small.set_pixel(x, y, LINE)
	return small


func pile(cx: float, base: float, k: float) -> void:
	ball(cx, base - 14 * k, 52 * k, 15 * k, POOP); ball(cx, base - 32 * k, 42 * k, 15 * k, POOP)
	ball(cx, base - 50 * k, 31 * k, 14 * k, POOP); ball(cx, base - 66 * k, 20 * k, 12 * k, POOP)
	ball(cx + 4 * k, base - 80 * k, 10 * k, 9 * k, POOP); ball(cx + 9 * k, base - 90 * k, 4 * k, 5 * k, POOP)


func boss_small(_step: int, facing: int) -> void:
	pile(55, 101, 1.0)
	eye(42, 58, 8, facing); eye(68, 58, 8, facing)
	flat(55, 76, 12, 4, "2c0c10")


func boss_large(step: int, facing: int) -> void:
	pile(32, 160, 0.5); pile(158, 160, 0.5)
	pile(95, 161, 1.62)
	ball(18, 96 + step * 3, 13, 11, POOP); ball(172, 96 - step * 3, 13, 11, POOP)   # fists
	ball(33, 106 + step * 2, 14, 8, POOP); ball(157, 106 - step * 2, 14, 8, POOP)
	eye(73, 88, 13, facing); eye(117, 88, 13, facing)
	for i in 9:                                                                    # cross eyebrows
		flat(60 + i * 3, 69 + i * 1.2, 3, 3, "2c180e"); flat(130 - i * 3, 69 + i * 1.2, 3, 3, "2c180e")
	flat(95, 121, 34, 12, "2c0c10")
	for i in 5: flat(71 + i * 12, 113, 5, 5, "ffffff")



func brows(cx: float, y: float, gap: float, n: int) -> void:
	for i in n:
		flat(cx - gap + i * 3, y + i * 1.2, 3, 3, "2c180e"); flat(cx + gap - i * 3, y + i * 1.2, 3, 3, "2c180e")


## The Ultimate: half of it is machine now. The other half is still poop.
func boss_metal(_step: int, facing: int) -> void:
	limb(Vector2(44, 104), Vector2(18, 86), 9, 13, POOP)                            # a fist with steel claws
	for i in 3: limb(Vector2(9 + i * 9, 78), Vector2(4 + i * 11, 60), 4, 1, STEEL)
	pile(100, 168, 1.5)
	clip = Rect2i(104, 0, 200, 400)
	ball(100, 147, 78, 22, STEEL); ball(100, 120, 63, 22, STEEL)
	ball(100, 93, 46, 21, STEEL); ball(100, 69, 30, 18, STEEL)
	clip = Rect2i(0, 0, 4096, 4096)
	for p: Vector2 in [Vector2(112, 152), Vector2(136, 150), Vector2(158, 146), Vector2(112, 128), Vector2(144, 124)]: flat(p.x, p.y, 2, 2, "1c2434")
	limb(Vector2(158, 108), Vector2(176, 92), 11, 12, STEEL)                         # and a cannon
	limb(Vector2(174, 94), Vector2(190, 66), 13, 13, STEEL)
	flat(192, 60, 10, 8, "0c1018"); flat(192, 60, 6, 5, "f09030"); flat(192, 60, 3, 2.5, "fff0b0")
	limb(Vector2(118, 58), Vector2(134, 30), 6, 1, STEEL)                            # one horn
	eye(80, 88, 12, facing)
	ball(122, 88, 13, 13, STEEL); flat(122, 88, 9, 9, "2a0408"); flat(122, 88, 6, 6, "e02030"); flat(120, 86, 2, 2, "ffd0c0")
	brows(100, 70, 34, 8)
	flat(100, 121, 33, 11, "2c0c10")
	for i in 3: flat(76 + i * 11, 113.5, 5, 5, "ffffff")
	for i in 3: limb(Vector2(108 + i * 11, 111), Vector2(108 + i * 11, 119), 4, 1.5, STEEL)


## The Mega: wings, a cape, golden armour, a sword, a cannon and a halo. It is poop.
func boss_mega(_step: int, facing: int) -> void:
	for side: float in [-1.0, 1.0]:                                                # wings
		for i in 7:
			var a := deg_to_rad(-72 + i * 17)
			limb(Vector2(120 + side * 30, 96), Vector2(120 + side * (30 + cos(a) * (88 - i * 5)), 96 + sin(a) * (88 - i * 5)), 9, 3.5, WHITE)
	ball(120, 150, 86, 46, RED)                                                    # the cape
	for i in 40:                                                                   # the halo
		var a := TAU * i / 40.0
		ball(120 + cos(a) * 26, 13 + sin(a) * 7, 3, 3, GOLD)
	pile(120, 198, 1.55)
	for tier: Array in [[186, 82], [159, 67], [130, 50]]:                           # golden bands
		for i in 41:
			var x: float = lerpf(-1, 1, i / 40.0)
			ball(120 + x * tier[1] * 0.97, tier[0] + sqrt(1.0 - x * x * 0.94) * 7, 4, 4, GOLD)
	for side: float in [-1.0, 1.0]:
		ball(120 + side * 62, 126, 22, 17, GOLD)                                     # shoulders
		limb(Vector2(120 + side * 62, 116), Vector2(120 + side * 78, 98), 6, 1, GOLD)
		limb(Vector2(120 + side * 24, 88), Vector2(120 + side * 44, 56), 6, 1, GOLD)  # horns
	limb(Vector2(54, 134), Vector2(34, 146), 10, 12, POOP)
	limb(Vector2(32, 138), Vector2(14, 58), 6, 1.5, STEEL)                          # the sword
	limb(Vector2(20, 138), Vector2(46, 132), 4, 4, GOLD)
	limb(Vector2(186, 134), Vector2(204, 146), 10, 12, POOP)
	limb(Vector2(204, 146), Vector2(222, 104), 13, 14, STEEL)                       # the cannon
	flat(224, 98, 11, 8, "0c1018"); flat(224, 98, 7, 5, "40a0ff"); flat(224, 98, 3, 2.5, "e0f8ff")
	eye(99, 112, 12, facing); eye(141, 112, 12, facing)
	brows(120, 94, 34, 8)
	ball(120, 92, 7, 8, ["082858", "1050a0", "2880e0", "70c0ff", "e0f8ff"])         # a jewel
	flat(120, 146, 33, 11, "2c0c10")
	for i in 5: flat(98 + i * 11, 138.5, 5, 5, "ffffff")


# ---- things

func litter() -> void:
	const CELL := 64
	start(Vector2i(CELL * 3, CELL * 4))
	for row in 4:
		for frame in 3:
			var corner := Vector2i(frame * CELL, row * CELL)
			at = Vector2(corner)
			clip = Rect2i(corner, Vector2i(CELL, CELL - 1))
			s = 1.0
			if row < 3: pile(32, 62, 0.55)
			if row > 0:
				var h: float = [0, 15, 27, 20][row]
				for i in 5: ball(14 + i * 9, 60 - absf(i - 2), 11, minf(h * (1.0 - absf(i - 2) * 0.3), 16), SAND)
				ball(32, 62 - h * 0.6, 23, h * 0.72, SAND)
				var rng := RandomNumberGenerator.new()
				rng.seed = 5
				for i in 60: # grains
					var p := corner + Vector2i(rng.randi_range(6, 57), rng.randi_range(int(62 - h * 1.2), 62))
					if img.get_pixelv(p).a > 0: img.set_pixelv(p, Color(SAND[rng.randi_range(0, 4)]))
			outline(Rect2i(corner, Vector2i(CELL, CELL)))
	img.save_png(CHARACTERS + "$!Sewer_Litter.png")
	clip = Rect2i(0, 0, 4096, 4096)


func lever() -> void:
	var tiles := Image.load_from_file(ProjectSettings.globalize_path("res://assets/tilesets/areas/sewer_objects.png"))
	tiles.convert(Image.FORMAT_RGBA8)
	var up := tiles.get_region(Rect2i(15 * 32, 2 * 32, 32, 32))
	var pulled := up.duplicate() as Image
	pulled.flip_x()
	for y in 32:
		for x in 32:
			var c := pulled.get_pixel(x, y)
			if c.a > 0 and c.r > c.g * 1.6 and c.r > c.b * 1.6: pulled.set_pixel(x, y, Color(c.g, c.r, c.b, c.a)) # the red knob goes green
	start(Vector2i(96, 128))
	for row in 4:
		for frame in 3: img.blit_rect(up if row == 0 else pulled, Rect2i(0, 0, 32, 32), Vector2i(frame, row) * 32)
	img.save_png(CHARACTERS + "$!Sewer_Lever.png")


func feather() -> void:
	start(Vector2i(96, 128))
	for row in 4:
		for frame in 3:
			var corner := Vector2i(frame, row) * 32
			at = Vector2(corner) + Vector2(0, [0, -1, 0][frame])
			s = 1.0
			for i in 9: ball(9 + i * 1.7, 24 - i * 1.9, 4.2 - absf(i - 4) * 0.5, 3.6 - absf(i - 4) * 0.4, ["8a4c14", "c87820", "f0a030", "ffd070", "fff0b0"])
			for i in 10: flat(6 + i * 1.9, 27 - i * 2.1, 0.8, 0.8, "fff8e0")
			outline(Rect2i(corner, Vector2i(32, 32)))
	img.save_png(CHARACTERS + "$!Sewer_Feather.png")


## 2B, from ManaDryad's sheet until she has one of her own: a short white bob, a black dress and a blindfold.
func two_b() -> void:
	img = Image.load_from_file(ProjectSettings.globalize_path(CHARACTERS + "$ManaDryad.png"))
	img.convert(Image.FORMAT_RGBA8)
	for y in img.get_height():
		for x in img.get_width():
			var c := img.get_pixel(x, y)
			if c.a == 0: continue
			var row := y / 32
			var ty := y % 32
			var skin := c.r > c.b * 1.12 and c.v > 0.5
			if ty > 17 and not skin: img.set_pixel(x, y, Color.from_hsv(0.65, 0.12, c.v * (0.30 if c.s > 0.2 else 0.26)))
			elif c.s > 0.3 and not skin: img.set_pixel(x, y, Color.from_hsv(0.65, 0.12, c.v * 0.3))
			if row < 3 and ty >= 9 and ty <= 11 and (skin or c.v < 0.45 or row == 0 and x % 32 >= 10 and x % 32 <= 21): img.set_pixel(x, y, Color("16161c"))
	img.save_png(CHARACTERS + "$2B.png")
