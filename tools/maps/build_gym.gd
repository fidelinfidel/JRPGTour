extends "res://tools/maps/map_builder.gd"
## Builds the gym (map 52) that turns up on the world map in the Strength gag, and puts the gag's events on the world map
## itself: the boulder on the road to the big city, the gym's front, and a place to stand for Crono.
##
## Run: Godot --headless --path . --script res://tools/maps/build_gym.gd    (-- --force to write them again)
## With --force, run build_lair.gd -- --force after it: the lair's events come after these in the world map's file.

# Story flags, by their place in data/database/system.tres.
const GYM_OPEN := 31
const BOULDER_MOVED := 33
const WORLD := "res://data/maps/Map001.json"


func _init() -> void:
	use("city", "gym")
	gym()
	world()
	quit(1 if failed else 0)


func gym() -> void:
	begin(52, "PokemonGym", 17, 15, [Rect2i(2, 4, 13, 8), Rect2i(7, 12, 3, 2)])
	ground("Flagstones", floor_cells.keys())
	ground("Lawn", area(3, 5, 3, 6) + area(11, 5, 3, 6))
	walls("timber wall")
	for x in [2, 14]:
		for y in [4, 11]: put("topiary", x, y)
	put("candelabra", 5, 4); put("candelabra", 11, 4)
	for y in [6, 9]: put("flower bed", 3, y); put("flower bed", 12, y)
	event("Leader", 8, 5, {sprite = "$GymLeader"})
	event("Statue1", 6, 10, {sprite = "$!Gym_Statue", fixed = true})
	event("Statue2", 10, 10, {sprite = "$!Gym_Statue", fixed = true})
	for i in 3: event("Exit%d" % (i + 1), 7 + i, 13, {touch = true, solid = false})
	finish(Vector2i(8, 12), [], 1)


func world() -> void:
	var text := FileAccess.get_file_as_string(WORLD)
	var from := text.find('"name": "Boulder"') if text.contains('"name": "Boulder"') else text.find('"name": "CityRocks"')
	from = text.rfind("\n  {", from)
	var to := text.find("\n ],\n \"party_follows\"")
	if from < 0 or to < from: fail("the world map's file isn't laid out as expected"); return
	title = "JRPGWorld"
	events = []
	for i in 9: events.append(null)                                                # the landmarks before it keep their numbers
	event("Boulder", 21, 63, {sprite = "$!Boulder", fixed = true, gone = BOULDER_MOVED})
	event("Gym", 30, 62, {sprite = "$!Gym", fixed = true, touch = true, only = GYM_OPEN})
	event("GymLeft", 29, 62, {only = GYM_OPEN, scene = false, fixed = true})
	event("GymRight", 31, 62, {only = GYM_OPEN, scene = false, fixed = true})
	event("BoulderCrono", 24, 62, {solid = false, scene = false})
	var added := []
	for e in events.slice(9): added.append(JSON.stringify(e, " ", false).indent("  "))
	FileAccess.open(WORLD, FileAccess.WRITE).store_string(text.substr(0, from) + "\n" + ",\n".join(added) + text.substr(to))
