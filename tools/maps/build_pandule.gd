extends "res://tools/maps/map_builder.gd"
## Builds the first map of dungeon 3, Ephemeral Fantasia's island: the harbour of Pandule (58), getting ready for the
## wedding. The scenes are in dialogue/pandule.dialogue. The way into town is still shut.
##
## Run: Godot --headless --path . --script res://tools/maps/build_pandule.gd    (-- --force to write it again)

const WAKING := 51       # PanduleWaking, by its place in data/database/system.tres: the party is lying on the dock
const W := 34
const H := 29


func _init() -> void:
	use("island", "pandule")
	harbour()
	quit(1 if failed else 0)


## The first row of sea in each column: a bay with a beach on the right, and the island's shores to either side.
func shore(x: int) -> int:
	return 7 if x < 1 or x > 32 else 11 if x < 2 or x > 31 else 15 if x < 19 else 17 if x < 21 else 19 if x < 30 else 17


func harbour() -> void:
	begin(58, "PanduleHarbour", W, H, [])
	ground("Sand", area(-1, -1, W + 2, H + 2))
	var sea := []
	var pier := area(4, 22, 13, 2) + area(15, 15, 2, 7)
	for x in range(-1, W + 1):
		for y in range(shore(x), H + 1): sea.append(Vector2i(x, y))
	ground("Sea", sea, "Ground2")
	ground("Cobbles", area(14, -1, 4, 8) + area(5, 7, 24, 7), "Ground2")
	for c: Vector2i in pier: put("dock planks", c.x, c.y, "Ground2")
	for at: Vector2i in [Vector2i(3, 23), Vector2i(17, 14)]: put("mooring post", at.x, at.y - 1)

	# the town behind its wall, and the arch over the road in
	put("white house", 1, 1); put("dome house", 7, 1); put("white house", 19, 1); put("dome house", 26, 1)
	put("wedding arch", 14, 2)
	for x in [0, 3, 6, 9, 12, 17, 20, 23, 26, 29, 32]: put("low wall", x, 6)
	for y in range(7, 15): for x in [15, 16]: put("petals", x, y)

	# the square
	put("bell tower", 24, 7)
	put("fruit stall", 7, 7)
	put("five-day sundial", 12, 10)
	put("banquet table", 18, 11); put("wedding cake", 20, 8)
	put("rose hedge", 28, 7)
	for at: Vector2i in [Vector2i(1, 7), Vector2i(29, 10), Vector2i(19, 13)]: put("palm tree", at.x, at.y)
	put("parasol", 25, 14)
	put("barrel", 10, 9); put("barrel", 11, 9)
	for at: Vector2i in [Vector2i(17, 8), Vector2i(23, 13), Vector2i(4, 13)]: put("amphora", at.x, at.y)
	for at: Vector2i in [Vector2i(22, 16), Vector2i(28, 17), Vector2i(12, 14), Vector2i(7, 14)]: put("shells", at.x, at.y)
	put("rowboat", 17, 19)

	event("Waking", 6, 22, {only = WAKING, solid = false})
	events[-1].pages[1].trigger = 3
	event("LyingCracen", 9, 23, {sprite = "$!Lying_Cracen", only = WAKING, scene = false, solid = false})
	event("LyingCrono", 11, 23, {sprite = "$!Lying_Crono", only = WAKING, scene = false, solid = false})
	event("LyingDeformed", 7, 23, {sprite = "$!Lying_Deformed", only = WAKING, scene = false, solid = false})
	event("LyingManaDryad", 10, 22, {sprite = "$!Lying_ManaDryad", only = WAKING, scene = false, solid = false})
	event("LyingMisterJRPG", 8, 22, {sprite = "$!Lying_MisterJRPG", only = WAKING, scene = false, solid = false})

	event("Ship", 9, 21, {sprite = "$!Pandule_Ship"})
	event("Rowboat", 17, 20)
	event("Rummy", 15, 6, {sprite = "$Rummy"})
	event("Delivery", 16, 6, {sprite = "$!Pandule_Goods", facing = 6})
	event("Mouse", 12, 12, {sprite = "$Mouse"})
	event("Sundial", 13, 11)
	event("Kyte", 14, 14, {sprite = "People2", index = 4, facing = 2})
	event("Jester", 21, 13, {sprite = "People3", index = 6})
	event("Wine", 10, 9)
	event("Wine2", 11, 9)
	event("Bell", 25, 13)
	event("Sunbather", 28, 16, {sprite = "People6", index = 5, facing = 4})
	event("Baker", 22, 10, {sprite = "People5", index = 5, facing = 4})
	tent("Tent", 4, 11)
	event("Fruit1", 6, 9, {sprite = "$!Pandule_Goods", facing = 4, scene = false})
	event("Fruit2", 23, 9, {sprite = "$!Pandule_Goods", facing = 2, scene = false})
	finish(Vector2i(9, 23), [], 0, {bgm = {"_class": "RPG::BGM", "name": "Town5", "volume": 80, "pitch": 100}, autoplay_bgm = true, display_name = "Pandule"})


## A tent is a sprite, so the ground under it is held by events nobody sees.
func tent(event_name: String, x: int, y: int) -> void:
	event(event_name, x, y, {sprite = "$!Pandule_Tent"})
	for c: Vector2i in [Vector2i(x - 1, y), Vector2i(x + 1, y), Vector2i(x - 1, y - 1), Vector2i(x, y - 1), Vector2i(x + 1, y - 1)]:
		event("%sSide%d" % [event_name, events.size()], c.x, c.y, {scene = false})
