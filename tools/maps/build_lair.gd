extends "res://tools/maps/map_builder.gd"
## Builds MisterJRPG's lair (maps 53 to 55) and puts its events on the maps outside: the seal over the Persona 5 cave, the
## traveller beside it, the lair itself on the world map, and someone in Onett who has heard of him.
##
## Run: Godot --headless --path . --script res://tools/maps/build_lair.gd    (-- --force to write them again)
## Run it again after build_gym.gd -- --force, which writes the world map's events from the boulder on afresh.

# Story flags, by their place in data/database/system.tres.
const DUNGEON_2 := 12
const DUNGEON_1 := 14
const CAVE_OPEN := 15
const LAIR_KNOWN := 34
const DOOR_OPEN := 35
const PAUSED := 36
const SWORD_TAKEN := 37
const JOINED := 38
const DUNGEON_3 := 39

const WORLD := "res://data/maps/Map001.json"
const ONETT := "res://data/maps/Map014.json"
# The rows of the sprites, by the way they face.
const EMPTY := 4
const DISC := 6


func _init() -> void:
	use("lair", "lair")
	snes_wing()
	ps1_wing()
	stream_room()
	world()
	onett()
	quit(1 if failed else 0)


func door(event_name: String, x: int, o := {}) -> void:
	event(event_name, x, 3, {sprite = "$!Lair_Door", fixed = true, touch = true}.merged(o, true))


func pedestal(event_name: String, x: int, y: int, o := {}) -> void:
	event(event_name, x, y, {sprite = "$!Lair_Pedestal", fixed = true}.merged(o, true))


func exits(x: int, y: int) -> void:
	for i in 3: event("Exit%d" % (i + 1), x + i, y, {touch = true, solid = false})


func snes_wing() -> void:
	begin(53, "LairSNESWing", 21, 16, [Rect2i(2, 4, 17, 9), Rect2i(9, 13, 3, 2)])
	ground("Floorboards", floor_cells.keys())
	walls("lair wall")
	put("pad rug", 8, 8, "Ground2")
	put("cartridge shelf", 2, 2); put("cartridge shelf B", 5, 2); put("cartridge shelf C", 13, 2)
	put("cardboard box", 8, 4); put("cardboard box", 18, 4)
	door("PS1Door", 10, {facing = 4})
	door("PS2Door", 17, {facing = 6})
	var games := ["ChronoTrigger", "FinalFantasyVI", "SecretOfMana", "SoulBlazer", "LufiaII", "BreathOfFireII",
		"Terranigma", "LiveALive", "BahamutLagoon", "SecretOfEvermore", "EVO", "Genealogy"]
	for i in 12: pedestal(games[i], [3, 5, 7, 13, 15, 17][i % 6], 7 if i < 6 else 11)
	event("Shelf1", 3, 4, {scene = true}); event("Shelf2", 6, 4); event("Shelf3", 14, 4)
	exits(9, 14)
	finish(Vector2i(10, 13), [], 1)


func ps1_wing() -> void:
	begin(54, "LairPS1Wing", 21, 16, [Rect2i(2, 4, 17, 9), Rect2i(9, 13, 3, 2)])
	ground("Flagstones", floor_cells.keys())
	walls("lair wall")
	put("disc shelf", 2, 2); put("disc shelf B", 5, 2); put("disc shelf half", 14, 2)
	put("live sign", 12, 2)
	put("case tower", 17, 3); put("case tower C", 18, 3)
	put("case piles", 2, 11); put("case tower B", 8, 11); put("case tower", 12, 11); put("cardboard boxes", 17, 11)
	door("DiscDoor", 10, {pulled = DOOR_OPEN})
	pedestal("Dragoon", 4, 7, {facing = DISC}); pedestal("Xenogears", 7, 7, {facing = DISC})
	pedestal("Suikoden", 13, 7, {facing = DISC}); pedestal("SagaFrontier", 16, 7, {facing = DISC})
	pedestal("Granstream", 4, 10, {facing = DISC})
	pedestal("Empty1", 7, 10, {facing = EMPTY, kept = DUNGEON_1})
	pedestal("Empty2", 13, 10, {facing = EMPTY, kept = DUNGEON_2})
	pedestal("Empty3", 16, 10, {facing = EMPTY, kept = DUNGEON_3})
	event("Shelf1", 3, 4); event("Shelf2", 6, 4); event("Shelf3", 15, 4); event("Towers", 17, 4)
	exits(9, 14)
	finish(Vector2i(10, 13), [], 53)


func stream_room() -> void:
	begin(55, "LairStreamRoom", 17, 14, [Rect2i(2, 4, 13, 7), Rect2i(7, 11, 3, 2)])
	ground("Floorboards", floor_cells.keys())
	walls("lair wall")
	put("purple rug", 7, 6, "Ground2")
	put("disc shelf", 2, 2); put("live sign", 5, 2); put("stream desk", 7, 2); put("disc shelf half", 12, 2)
	put("gaming chair", 8, 5)
	put("couch", 2, 8); put("case piles", 13, 8); put("cardboard box", 2, 7)
	event("MisterJRPG", 8, 5, {sprite = "$MisterJRPG", facing = 8, fixed = true, gone = JOINED})
	# At a save point: he can turn round.
	var up := page({sprite = "$MisterJRPG", facing = 2}, PAUSED, true)
	up.list[0].parameters = events[-1].pages[0].list[0].parameters
	events[-1].pages.insert(1, up)
	event("Sword", 12, 6, {sprite = "$!Lair_Sword", fixed = true, pulled = SWORD_TAKEN})
	event("Desk", 9, 4)
	exits(7, 12)
	finish(Vector2i(8, 11), [], 54)


## What a map's file holds from the start of the event called this.
func start_of(text: String, event_name: String) -> int:
	var at := text.find('"name": "%s"' % event_name)
	return -1 if at < 0 else text.rfind("\n  {", at)


func world() -> void:
	var text := FileAccess.get_file_as_string(WORLD)
	title = "JRPGWorld"
	events = []
	for i in 6: events.append(null)
	# Sealed until PersonaCaveOpen, then the way in it always was.
	event("PersonaCave1", 27, 81, {sprite = "$!Lair_Seal", fixed = true, touch = true})
	var open := page({touch = true, solid = false}, CAVE_OPEN, true)
	open.list[0].parameters = events[-1].pages[0].list[0].parameters
	events[-1].pages.append(open)
	var from := start_of(text, "PersonaCave1")
	var to := start_of(text, "BigCity1")
	if from < 0 or to < from: fail("the world map's file isn't laid out as expected"); return
	text = text.substr(0, from) + "\n" + JSON.stringify(events[-1], " ", false).indent("  ") + "," + text.substr(to)

	events = []
	for i in 14: events.append(null)                                               # the boulder's and the gym's keep their numbers
	event("Lair", 52, 35, {sprite = "$!Lair", fixed = true, touch = true, only = LAIR_KNOWN})
	event("LairLeft", 51, 35, {only = LAIR_KNOWN, scene = false, fixed = true})
	event("LairRight", 53, 35, {only = LAIR_KNOWN, scene = false, fixed = true})
	event("Traveller", 25, 82, {sprite = "People1", index = 6, facing = 6, gone = CAVE_OPEN})
	append(WORLD, text, "Lair", events.slice(14), "\n ],\n \"party_follows\"")


func onett() -> void:
	if start_of(FileAccess.get_file_as_string(ONETT), "HeroFan") > 0: return    # already there, and build_lab.gd's come after
	title = "JRPGTown_2_Onett"
	events = []
	for i in 40: events.append(null)
	event("HeroFan", 33, 5, {sprite = "People1", index = 4})
	append(ONETT, FileAccess.get_file_as_string(ONETT), "HeroFan", events.slice(40), "\n ]\n}")


## Puts events at the end of a map's list, in place of any put there before, the first of them called first.
func append(path: String, text: String, first: String, list: Array, ending: String) -> void:
	var to := text.rfind(ending)
	if to < 0: fail("%s isn't laid out as expected" % path); return
	var from := start_of(text, first)
	var head := text.substr(0, from) if from > 0 else text.substr(0, to) + ","
	FileAccess.open(path, FileAccess.WRITE).store_string(head + "\n" + ",\n".join(list.map(func(e: Dictionary) -> String: return JSON.stringify(e, " ", false).indent("  "))) + text.substr(to))
