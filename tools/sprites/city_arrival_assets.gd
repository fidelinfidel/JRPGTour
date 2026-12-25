extends SceneTree
## Makes the big city arrival scene's own art and sound:
##   assets/graphics/Characters/$Poo.png   a shaven-headed prince in a white gi, drawn below in letters
##   assets/graphics/System/Balloon.png    gains an 11th row, the "sad" balloon (the other ten aren't touched)
##   assets/audio/SE/Fart.wav              a small one, synthesised here
##
## Run: Godot --headless --path . --script res://tools/sprites/city_arrival_assets.gd
## then: Godot --headless --path . --import

const CHARACTERS := "res://assets/graphics/Characters/"
const BALLOON := "res://assets/graphics/System/Balloon.png"
const CELL := 32

## Poo, a letter a pixel (22 wide, 32 tall). He faces left in the side view; right is its mirror image.
const INKS := {
	"K": "332222", "h": "665050", "s": "eeaa88", "d": "cc9977", "c": "ee8888",
	"w": "eeeeee", "l": "cccccc", "g": "99aa88", "t": "557766", "u": "3f5a4c",
}

const HEAD_FRONT := [
	"..........KKK..K......",
	"........KKKKK.K.......",
	".......KKhKKKKK.......",
	".....KKKhKKKKKKKK.....",
	"....KKssKKKKKKssKK....",
	"...KKssssKKKKssssKK...",
	"..KKssssssssssssssKK..",
	"..KssssssssssssssssK..",
	".KsssKKKssssssKKKsssK.",
	"KKsssKKKKssssKKKKsssKK",
	"KdssssKKKKssKKKKssssdK",
	"KdssssKKssssssKKssssdK",
	"KKssssKKssssssKKssssKK",
	".KccccssssKKssssccccK.",
	".KKcccsssssssssscccKK.",
	"..KcccssKKKKKKsscccK..",
	"..KKccssssssssssccKK..",
	"...KKssssssssssssKK...",
	".....KKssssssssKK.....",
]
const HEAD_SIDE := [
	"..........KKK.KK......",
	"........KKKKKK.K......",
	".......KKhKKKKK.......",
	".....KKKhKKKKKKKK.....",
	"....KKsssKKKKKKssKK...",
	"...KKsssssKKKKssssKK..",
	"...KssssssssssssssKK..",
	"..KKsssssssssssssssK..",
	"..KKKKsssssssssssssK..",
	"..KsKKKssssdddsssssKK.",
	"..KssKKsssKdddsssssKK.",
	"..KssKKsssKddssssssKK.",
	".KKssKKssssKdssssssK..",
	".KssssssssssssssssKK..",
	".KKsscccssssssssssKK..",
	"..KKKcccsssssssssKK...",
	"..KsscccssssssssKK....",
	"...KKssssssssssKK.....",
	".....KKKsssssKK.......",
]
const HEAD_BACK := [
	"..........KKK..K......",
	"........KKKKK.K.......",
	".......KKhKKKKK.......",
	".....KKKhKKKKKKKK.....",
	"....KKsKhKKKKKKsKK....",
	"...KKsssKhKKKKsssKK...",
	"..KKssssKKhKKKssssKK..",
	"..KssssssKKKKssssssK..",
	".KssssssssKKssssssssK.",
	"KKssssssssssssssssssKK",
	"KdssssssssssssssssssdK",
	"KdssssssssssssssssssdK",
	"KKssssssssssssssssssKK",
	".KssssssssssssssssssK.",
	".KKssssssssssssssssKK.",
	"..KddssssssssssssddK..",
	"..KKddssssssssssddKK..",
	"...KKddssssssssddKK...",
	".....KKddddddddKK.....",
]
const BODY_FRONT := [
	"....KKggKKssKKggKK....",
	"...KKgwggKssKggwgKK...",
	"..KsKgwwgKKKKgwwgKsK..",
	".KssKgwwwgKKgwwwgKssK.",
	".KsKKwwwwwggwwwwlKKsK.",
	".KssKKKKKKKKKKKKKKssK.",
	"..KKKgKKKKKKKKKwgKKK..",
	"....KgwwwKwKlwwwgK....",
	"....KtttttKwKttttK....",
	"....KttttttKutttuK....",
]
const BODY_BACK := [
	"....KKggggggggggKK....",
	"...KKgwwwwwwwwwwgKK...",
	"..KsKgwwwwwwwwwwgKsK..",
	".KssKgwwwwwwwwwwgKssK.",
	".KsKKglwwwwwwwwlgKKsK.",
	".KssKKKKKKKKKKKKKKssK.",
	"..KKKgwwwKKKKwwwgKKK..",
	"....KgwwwwKKwwwwgK....",
	"....KttttttttttttK....",
	"....KutttttuutttuK....",
]
const BODY_SIDE := [
	"......KKggggggKK......",
	".....KKgwwwwwwgKK.....",
	".....KgwwwwwwwwgK.....",
	".....KgwwwwwwwwgK.....",
	".....KwwwwwwwwwgK.....",
	".....KKKKKKKKKKKK.....",
	".....KKKKKKKKKKKK.....",
	".....KgwwwwwwwwgK.....",
	".....KttttttttttK.....",
	".....KtttttttttuK.....",
]
const LEGS := ["....KutttuKKutttuK....", ".....KuuuK..KuuuK.....", ".....KKKKK..KKKKK....."]
const LEGS_STEP := ["....KuuuuuKKutttuK....", ".....KKKKK..KuuuK.....", "............KKKKK....."]
const LEGS_SIDE := ["......KuttttttuK......", "......KKuuuuuuK.......", "......KKKKKKKK........"]
const LEGS_SIDE_STEP := [".....KttttKKttttuK....", "....KuuuKK..KKuuuK....", "....KKKKK....KKKKK...."]
const ARM_SIDE := [".KKKK.", "KssssK", "KssssK", "KssssK", "KsssdK", ".KssK.", "..KK.."]

func _init() -> void:
	# Poo is edited in Aseprite now, so his sheet is only drawn afresh from the letters with  -- --force
	if not FileAccess.file_exists("res://art/sprites/Poo.aseprite") or "--force" in OS.get_cmdline_user_args(): poo()
	sad_balloon()
	fart()
	quit()


func load_image(path: String) -> Image:
	var img := Image.load_from_file(ProjectSettings.globalize_path(path))
	img.convert(Image.FORMAT_RGBA8)
	return img


func poo() -> void:
	var img := Image.create_empty(CELL * 3, CELL * 4, false, Image.FORMAT_RGBA8)
	for frame in 3:
		var step: int = frame - 1  # -1 and 1 are the two strides, 0 is standing
		front(img, frame, 0, HEAD_FRONT, BODY_FRONT, step)
		front(img, frame, 3, HEAD_BACK, BODY_BACK, step)
		side(img, frame, step)
	for frame in 3:  # facing right
		for y in CELL:
			for x in CELL: img.set_pixel(frame * CELL + x, CELL * 2 + y, img.get_pixel(frame * CELL + CELL - 1 - x, CELL + y))
	img.save_png(CHARACTERS + "$Poo.png")
	print("$Poo.png ", img.get_size())


func front(img: Image, frame: int, row: int, head: Array, body: Array, step: int) -> void:
	stamp(img, frame, row, 5, 0, head)
	stamp(img, frame, row, 5, 19, body)
	stamp(img, frame, row, 5, 29, LEGS if step == 0 else LEGS_STEP, step > 0)
	if step == 0: return
	# The arm on the side of the planted leg swings up a pixel.
	var left := 5 if step > 0 else 23
	for y in range(20, 26):
		for x in range(left, left + 4):
			var at := Vector2i(frame * CELL + x, row * CELL + y)
			if y >= 21 or img.get_pixelv(at).a < 0.5: img.set_pixelv(at, img.get_pixelv(at + Vector2i(0, 1)))


func side(img: Image, frame: int, step: int) -> void:
	stamp(img, frame, 1, 5, 0, HEAD_SIDE)
	stamp(img, frame, 1, 5, 19, BODY_SIDE)
	stamp(img, frame, 1, 5, 29, LEGS_SIDE if step == 0 else LEGS_SIDE_STEP)
	for i in ARM_SIDE.size(): stamp(img, frame, 1, 13 + step * (i / 2), 21 + i, [ARM_SIDE[i]])


func stamp(img: Image, frame: int, row: int, left: int, top: int, art: Array, mirrored := false) -> void:
	for y in art.size():
		var line: String = art[y]
		if art.size() > 1 and line.length() != 22: push_error("%s is %d wide" % [line, line.length()])
		if mirrored: line = line.reverse()
		for x in line.length():
			if line[x] != ".": img.set_pixel(frame * CELL + left + x, row * CELL + top + y, Color(INKS[line[x]]))

## Bubbles copied from the "zzz" row, whose second frame is empty; a sad face with a tear running down it.
func sad_balloon() -> void:
	var old := load_image(BALLOON)
	var img := Image.create_empty(CELL * 8, CELL * 11, false, Image.FORMAT_RGBA8)
	img.blit_rect(old, Rect2i(0, 0, CELL * 8, CELL * 10), Vector2i.ZERO)
	var ink := Color("4c6cb3")
	for frame in 8:
		img.blit_rect(old, Rect2i(CELL * mini(frame, 1), CELL * 9, CELL, CELL), Vector2i(CELL * frame, CELL * 10))
		if frame == 0: continue
		var face := []
		for x in [10, 11, 19, 20]: for y in [10, 11, 12]: face.append(Vector2i(x, y))
		face.append_array([Vector2i(8, 9), Vector2i(9, 8), Vector2i(10, 7), Vector2i(11, 7), Vector2i(19, 7), Vector2i(20, 7), Vector2i(21, 8), Vector2i(22, 9)])
		for x in range(13, 18): for y in [16, 17]: face.append(Vector2i(x, y))
		for p in [Vector2i(12, 17), Vector2i(12, 18), Vector2i(11, 18), Vector2i(11, 19), Vector2i(18, 17), Vector2i(18, 18), Vector2i(19, 18), Vector2i(19, 19)]: face.append(p)
		for p in face: img.set_pixel(CELL * frame + p.x, CELL * 10 + p.y, ink)
		if frame >= 2:
			var y := 12 + mini(frame, 6)
			for p in [Vector2i(22, y), Vector2i(21, y + 1), Vector2i(22, y + 1), Vector2i(23, y + 1), Vector2i(21, y + 2), Vector2i(22, y + 2), Vector2i(23, y + 2)]:
				img.set_pixel(CELL * frame + p.x, CELL * 10 + p.y, Color("64a7db"))
	img.save_png(BALLOON)
	print("Balloon.png ", img.get_size())


## A buzz whose pitch sags and flutters, muffled, ending in a couple of splutters.
func fart() -> void:
	const RATE := 22050
	const LENGTH := 0.55
	var rng := RandomNumberGenerator.new()
	rng.seed = 7
	var samples := PackedFloat32Array()
	var phase := 0.0
	var jitter := 0.0
	var low := 0.0
	var low2 := 0.0
	var peak := 0.0
	for i in int(RATE * LENGTH):
		var t := i / float(RATE)
		if i % 180 == 0: jitter = rng.randf_range(-0.18, 0.18)
		var pitch := lerpf(135.0, 72.0, t / LENGTH) * (1.0 + jitter + 0.10 * sin(TAU * 17.0 * t))
		phase = fmod(phase + pitch / RATE, 1.0)
		var buzz := (1.0 if phase < 0.28 else -0.4) + rng.randf_range(-0.22, 0.22)
		low += (buzz - low) * 0.22
		low2 += (low - low2) * 0.30
		var loud := minf(t / 0.015, 1.0) * pow(1.0 - t / LENGTH, 0.6)
		if t > 0.36: loud *= 0.35 + 0.65 * float(sin(TAU * 21.0 * t) > 0.0)
		samples.append(low2 * loud)
		peak = maxf(peak, absf(samples[i]))
	var data := PackedByteArray()
	data.resize(samples.size() * 2)
	for i in samples.size(): data.encode_s16(i * 2, int(samples[i] / peak * 0.8 * 32767))
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.mix_rate = RATE
	wav.data = data
	print("Fart.wav ", error_string(wav.save_to_wav("res://assets/audio/SE/Fart.wav")))
