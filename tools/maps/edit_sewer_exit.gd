extends "res://tools/maps/map_builder.gd"
## Adds the way out of the sewers to maps that already exist, without touching anything else on them:
##   Throne Room (51)   the poop throne, which splits open once the boss is beaten
##   The Works (27)     the drain everyone climbs out of, and the party for that scene
##   Fidel's city inn (24)  the party again, for the arrival
## Running it again replaces only what it added. edit_dinner.gd adds to the inn after this, so run that again too. Run it again after  build_sewer.gd -- --force
##
## Run: Godot --headless --path . --script res://tools/maps/edit_sewer_exit.gd

# Story flags, by their place in data/database/system.tres.
const CLEARED := 12
const PARTY_HERE := 45
const PARTY := {Crono = "$Crono", MisterJRPG = "$MisterJRPG", ManaDryad = "$ManaDryad", Deformed = "$Deformed"}


func _init() -> void:
	scene_file = "sewers"
	open("Map051", "SewerThroneRoom", "Throne")
	event("Throne", 11, 5, {sprite = "$!Sewer_Throne", only = CLEARED, facing = 2, touch = true})
	save("Map051")
	open("Map027", "BigCityWorks", "Drain")
	event("Drain", 18, 13, {sprite = "$!Sewer_Grate", only = PARTY_HERE, facing = 2, scene = false, solid = false})
	party(18, 13)
	save("Map027")
	open("Map024", "BigCityInn", "Crono")
	party(10, 13)
	save("Map024")
	quit(1 if failed else 0)


func party(x: int, y: int) -> void:
	for n: String in PARTY: event(n, x, y, {sprite = PARTY[n], only = PARTY_HERE, facing = 2, scene = false, solid = false})

