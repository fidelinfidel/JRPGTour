# Adding a game's battle music

Songs you put in this folder stay on this computer. Git ignores them, Godot doesn't import them, and playtest builds
leave them out unless you ask for them.

## Add a song

1. **Put the file in this folder.** MP3, OGG and WAV work. For anything else (FLAC, M4A), convert it first, for example
   with Audacity: File > Export Audio. OGG loops most smoothly. The name can be anything without folders in it, for
   example `suikoden_battle.mp3`.
2. **Open `data/battle_music.cfg`** in any text editor and add this at the bottom, without semicolons:

   ```
   [Suikoden]
   file="suikoden_battle.mp3"
   ```

   The name in `[ ]` is the game's name on the tour list. Capitals, spaces and punctuation don't matter.
3. **In the game, open Options** (title screen or menu) and turn **Stream-safe music** off. It is on at first.
4. **Listen:** menu > Debug > Battle music, and pick the game. It says "(no file)" next to a game if the file's name in
   the list doesn't match the one in this folder. If it only buzzes, the list has a typing mistake (or is still empty).

You don't need to restart the game after changing the list or the files. Changes count from the next battle.

## Volume and loop

Add any of these under the `file=` line:

```
volume=80          ; 0 to 100. Try 60 to 80 if a song is louder than the rest of the game.
loop_start=4.25    ; seconds into the song that it jumps back to. Leave it out to go back to the very start.
loop_end=92.5      ; seconds into the song where it jumps back. Leave it out to play to the end of the file.
```

To find the loop, open the song in Audacity. `loop_end` is a moment late in the song, before any fade-out, that sounds
the same as an earlier one. `loop_start` is that earlier moment. Most battle themes play an intro, then the same section
twice: the loop is from the start of that section to the start of its repeat.

## Music you're allowed to stream

Add `cleared=true` under a song you have permission to stream: licensed, royalty-free or made for the game. It then plays
with Stream-safe music on too. Buying a song or a soundtrack does **not** give permission to stream it.

If cleared music should also be on GitHub and in every build, put the file in `assets/audio/BGM` instead of here. The
list entry stays the same.

## Which song plays

- A boss's own song wins. A boss without one keeps the boss theme.
- In a fight with several games, it's the first game that has a song it can play.
- If a file is missing, or Stream-safe music is on, the usual battle music plays instead.

## Playtest builds

`python tools/build.py` leaves this folder out. `python tools/build.py --with-battle-music` puts the songs in, and adds
"-with-real-music" to the build's name so you don't share it by mistake. It prints which one it did.
