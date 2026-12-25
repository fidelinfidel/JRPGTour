extends SceneTree
## Drawing pieces shared by the scripts that make first-draft art: shaded balls, flat ovals, limbs and outlines, in
## five-step colour ramps from dark to light. See sewer_assets.gd and gym_assets.gd.

const CHARACTERS := "res://assets/graphics/Characters/"
const BATTLERS := "res://assets/graphics/Battlers/"
const POOP := ["2c180e", "57321c", "7f4c28", "a86c38", "cf9450"]
const GOLD := ["4a3008", "8a6414", "c49a24", "ecc83c", "fff08c"]
const GREEN := ["14301a", "2c6030", "48903c", "78bc4c", "b8e478"]
const SAND := ["6a5a48", "9a8668", "c4b08c", "dccca8", "f2e8cc"]
const RED := ["400c14", "7c1c28", "b43440", "dc6060", "f09c94"]
const WHITE := ["606078", "a8a8bc", "d8d8e4", "f4f4fa", "ffffff"]
const STEEL := ["1c2434", "44546c", "7488a4", "a8bcd0", "eaf4fc"]
const LINE := Color("1c1014")

var img: Image
var at := Vector2.ZERO
var s := 1.0
var clip := Rect2i(0, 0, 4096, 4096)



# ---- drawing

func start(size: Vector2i) -> void:
	img = Image.create(size.x, size.y, false, Image.FORMAT_RGBA8)


## A shaded ball, lit from the top left. Everything is measured at battle size and scaled by s.
func ball(cx: float, cy: float, rx: float, ry: float, ramp: Array) -> void:
	var c := at + Vector2(cx, cy) * s
	var r := Vector2(maxf(rx * s, 0.8), maxf(ry * s, 0.8))
	for y in range(floori(c.y - r.y), ceili(c.y + r.y) + 1):
		for x in range(floori(c.x - r.x), ceili(c.x + r.x) + 1):
			var p := (Vector2(x + 0.5, y + 0.5) - c) / r
			var d := p.length_squared()
			if d > 1.0: continue
			var n := Vector3(p.x, p.y, sqrt(1.0 - d))
			var light := n.dot(Vector3(-0.45, -0.65, 0.61))
			var dither := 0.05 if (x + y) % 2 else -0.05
			dot(x, y, Color(ramp[clampi(int((light * 0.62 + 0.42 + dither) * 5), 0, 4)]))


func flat(cx: float, cy: float, rx: float, ry: float, color: String) -> void:
	var c := at + Vector2(cx, cy) * s
	var r := Vector2(maxf(rx * s, 0.7), maxf(ry * s, 0.7))
	for y in range(floori(c.y - r.y), ceili(c.y + r.y) + 1):
		for x in range(floori(c.x - r.x), ceili(c.x + r.x) + 1):
			if ((Vector2(x + 0.5, y + 0.5) - c) / r).length_squared() <= 1.0: dot(x, y, Color(color))


func dot(x: int, y: int, color: Color) -> void:
	if clip.has_point(Vector2i(x, y)) and x >= 0 and y >= 0 and x < img.get_width() and y < img.get_height(): img.set_pixel(x, y, color)


## A dark line round everything drawn so far, inside one cell.
func outline(cell: Rect2i) -> void:
	var before := img.duplicate() as Image
	for y in range(cell.position.y, cell.end.y):
		for x in range(cell.position.x, cell.end.x):
			if before.get_pixel(x, y).a > 0: continue
			for d: Vector2i in [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]:
				var n: Vector2i = Vector2i(x, y) + d
				if cell.has_point(n) and before.get_pixelv(n).a > 0:
					img.set_pixel(x, y, LINE)
					break


func battler(file: String, size: Vector2i, art: Callable, scale: float) -> void:
	start(size)
	at = Vector2.ZERO
	s = scale
	art.call(0, 2)
	outline(Rect2i(Vector2i.ZERO, size))
	img.save_png(BATTLERS + file + ".png")


## Three walking frames in four directions, the battle picture made small.
func walker(file: String, cell: int, art: Callable, size: Vector2) -> void:
	start(Vector2i(cell * 3, cell * 4))
	s = (cell - 2) / maxf(size.x, size.y)
	for row in 4:
		for frame in 3:
			var corner := Vector2i(frame * cell, row * cell)
			at = Vector2(corner) + Vector2((cell - size.x * s) / 2, cell - size.y * s)
			art.call([-1, 0, 1][frame], [2, 4, 6, 8][row])
			outline(Rect2i(corner, Vector2i(cell, cell)))
	img.save_png(CHARACTERS + file + ".png")


## A row of balls from one point to another, getting thinner or thicker: arms, blades, feathers.
func limb(from: Vector2, to: Vector2, r0: float, r1: float, ramp: Array) -> void:
	var n := maxi(2, int(from.distance_to(to) / 3.0))
	for i in n + 1:
		var p := from.lerp(to, i / float(n))
		var r := lerpf(r0, r1, i / float(n))
		ball(p.x, p.y, r, r, ramp)

