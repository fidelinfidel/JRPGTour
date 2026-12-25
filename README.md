# JRPG Tour – Cracen's Bizarre Adventure (Godot port)

Godot 4.8 (C#, .NET 10) port of the RPG Maker VX Ace project in
`C:\Users\tfryg\Documents\RPGVXAce\jrpgrpg`. The original project is only read, never modified.

## Layout

| Path | What |
|---|---|
| `scenes/Main.tscn` | Entry scene (title → map loop). |
| `scenes/maps/MapNNN.tscn` | One scene per RPG Maker map. Tile layers `Ground`, `Ground2`, `Shadows`, `Upper` are normal TileMapLayers, so they can be edited in Godot. |
| `resources/tilesets/tileset_NN.tres` | TileSets. Custom data `rm_flags` holds the RPG Maker passability flags (bits 0x01 down, 0x02 left, 0x04 right, 0x08 up blocked; 0x10 "star"/above characters; 0x20 ladder; 0x40 bush; 0x80 counter). |
| `assets/tilesets/baked/` | A1–A4 autotiles pre-assembled: one row per autotile kind, one column per shape (water has animation frames). |
| `data/maps/MapNNN.json` | Map settings and events (pages, conditions, command lists). |
| `data/db/*.json` | Database (actors, classes, items, skills, enemies, system...). |
| `scripts/core` | Autoloads: `Db` (database), `State` (switches/variables/party), `AudioPlayer`; `SaveSystem` (save slots). |
| `scripts/map` | `GameMap`, `Character`, `Player`, `MapEvent`, `MoveRouteRunner`. |
| `scripts/interp/Interpreter.cs` | Event command interpreter (port of `Game_Interpreter`). |
| `scripts/ui` | Window skin, message box (faces, `\n<Name>` name box, choices, text codes), pictures, title. |
| `tools/convert_rmvxa.py` | The converter. |

## Re-running the converter

Needs Python 3 with Pillow. Overwrites everything under `assets/`, `data/`, `resources/tilesets/` and
`scenes/maps/`, so **don't re-run it after you start editing maps in Godot** (or convert into a scratch
folder and copy over only what you need).

```
python tools/convert_rmvxa.py "C:/Users/tfryg/Documents/RPGVXAce/jrpgrpg" .
```

RTP files (default RPG Maker graphics/audio) are read from
`C:/Program Files (x86)/Common Files/Enterbrain/RGSS3/RPGVXAce`; only the ones the game references are copied.

## Status

Working: title screen, all 14 maps with autotiles/animated water/shadows, RPG Maker passability, player
movement and dashing, events (pages, conditions, triggers: action/touch/autorun/parallel), move routes,
messages with faces/name boxes/choices, switches/variables/self switches, items, party changes, transfers
with fades, screen fade/tint/flash/shake, pictures, BGM/BGS/ME/SE, balloons.
Save/load: 16 slots in `user://saves/saveNN.json` (on Windows:
`%APPDATA%\Godot\app_userdata\JRPG Tour - Cracen's Bizarre Adventure\saves`), menu (Esc/X) with Save and
Game End, title Continue, and the save/menu-access, Open Save Screen, Game Over and Return to Title event
commands. A save stores game state, the current map's event positions, music and screen state; an event
that was running when saving (Open Save Screen) does not resume after loading.

Not ported yet: battles (Battle Processing currently counts as a win), the rest of the main menu
(items, skills, equipment, status), shops,
name input, timers, party followers, bush/ladder visuals, script calls.

## Licensing note

Most tilesets, characters and audio come from the RPG Maker VX Ace RTP (plus the ModernDay pack); check
their licence terms before shipping outside RPG Maker. The VL Gothic font is freely licensed.
