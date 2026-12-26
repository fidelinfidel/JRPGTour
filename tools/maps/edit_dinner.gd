extends "res://tools/maps/map_builder.gd"
## The poisoned dinner (dialogue/dinner.dialogue): builds the kitchen of Fidel's city inn (map 57), and adds the cast to two
## maps that already exist, without touching anything else on them:
##   Fidel's city inn (24)   the door to the kitchen, the party in their seats, the pizza, and the event that starts the dinner
##   the temple (26)         the followers who have had enough, and the robes they leave on the floor
## Running it again replaces only what it added, and the kitchen only with  -- --force
##
## Run: Godot --headless --path . --script res://tools/maps/edit_dinner.gd

# Story flags, by their place in data/database/system.tres.
const PLAYING := 47    # DinnerPlaying: the cast is there
const DUE := 48        # DinnerDue: it starts as soon as the player can move
const FLOCK := [[9, 11], [11, 11], [13, 11], [10, 12], [12, 12], [9, 13], [11, 13], [13, 13], [8, 12], [14, 12]]


func _init() -> void:
	use("city", "dinner")
	kitchen()

	open("Map024", "BigCityInn", "Dinner")
	event("Dinner", 0, 0, {only = DUE, solid = false})
	events[-1].pages[1].trigger = 3
	# Everyone's own picture, made for their own seat at the table at 5,8.
	var seats := {Cracen = [5, 8], Deformed = [6, 8], ManaDryad = [4, 9], MisterJRPG = [7, 9], Crono = [6, 10]}
	for n: String in seats: event("Seat" + n, seats[n][0], seats[n][1], {sprite = "$!Meal_" + n, only = PLAYING, scene = false})
	event("Pizza", 6, 9, {sprite = "$!Meal_Pizza", only = PLAYING, scene = false})
	# Over the table, which would hide the pizza and the heads that land on it.
	for e in events.slice(first + 1): e.pages[-1].priority_type = 2
	event("Stray", 6, 10, {sprite = "$Crono", only = PLAYING, scene = false, solid = false})
	# In the wall behind the counter, always there.
	event("KitchenDoor", 10, 4, {sprite = "$!Kitchen_Door"})
	save("Map024")

	open("Map026", "BigCityTemple", "Flock1")
	for i in FLOCK.size(): event("Flock%d" % (i + 1), FLOCK[i][0], FLOCK[i][1] + 9, {sprite = "$BGG_Hooded", only = PLAYING, facing = 8, scene = false})
	for i in FLOCK.size(): event("Robe%d" % (i + 1), FLOCK[i][0], FLOCK[i][1], {sprite = "$!Robe", only = PLAYING, scene = false, solid = false})
	save("Map026")
	quit(1 if failed else 0)


func kitchen() -> void:
	begin(57, "BigCityInnKitchen", 19, 15, [Rect2i(4, 4, 11, 7), Rect2i(9, 11, 1, 1)])
	ground("Floorboards", floor_cells.keys())
	walls("timber wall")
	put("goods shelf", 4, 3); put("stove", 9, 3); put("bottle shelf", 12, 3)
	put("counter", 6, 6)
	put("sacks", 4, 9); put("barrel", 4, 10); put("crate", 5, 10)
	put("beer barrels", 12, 8); put("doormat", 9, 10, "Ground2")
	event("Fidel", 9, 5, {sprite = "$Fidel", facing = 8, scene = false})
	event("Sauce", 6, 6, {sprite = "$!Meal_Sauce", scene = false, animate = true})
	event("Slice", 10, 6, {sprite = "$!Meal_Slice", scene = false, solid = false})
	event("Crono", 9, 8, {sprite = "$Crono", facing = 8, scene = false})
	event("Filly", 10, 8, {sprite = "Animal", index = 1, facing = 8, scene = false})
	event("Intruder", 5, 6, {sprite = "$BGG_Hooded", facing = 6, scene = false, solid = false})
	finish(Vector2i(9, 10), [], 24)
