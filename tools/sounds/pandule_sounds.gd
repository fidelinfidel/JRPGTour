extends SceneTree
## Makes Pandule's sounds from nothing: the guitar song in two parts (the backing, and the guitar, which goes quiet when a
## note is missed), its notes for the minigame (data/guitar/bridal.json), the wedding bell, and Crono's bark.
## The song is Wagner's Bridal Chorus, played once as written and once in quavers: 101 notes, as many as in Cracen's own
## performance on stream.
##
## Run: Godot --headless --path . --script res://tools/sounds/pandule_sounds.gd    then: Godot --headless --path . --import

const RATE := 22050
const BPM := 108.0
const COUNT_IN := 4.0          # beats before the first note
# [semitones from the F the song is in, beats]
const LINES := [
	[[-5, 1.0], [0, 0.75], [0, 0.25], [0, 2.0]],
	[[-5, 1.0], [2, 0.75], [-1, 0.25], [0, 2.0]],
	[[-5, 1.0], [0, 0.75], [5, 0.25], [5, 1.0], [4, 0.75], [2, 0.25]],
	[[0, 1.0], [-1, 0.75], [0, 0.25], [2, 2.0]],
	[[-5, 1.0], [0, 0.75], [0, 0.25], [0, 2.0]],
	[[-5, 1.0], [2, 0.75], [-1, 0.25], [0, 2.0]],
	[[-5, 1.0], [0, 0.75], [4, 0.25], [7, 1.0], [4, 0.75], [0, 0.25]],
	[[2, 1.0], [4, 0.75], [2, 0.25], [0, 2.0]],
]
const ROOTS := [[0, 0], [-5, 0], [0, 5], [0, -5], [0, 0], [-5, 0], [0, 0], [-5, 0]]     # a chord for each half of a line

var rng := RandomNumberGenerator.new()


func _init() -> void:
	rng.seed = 70
	song()
	bell()
	bark()
	quit()


func song() -> void:
	var beat := 60.0 / BPM
	var guitar := silence((COUNT_IN + 64 + 6) * beat)
	var band := silence((COUNT_IN + 64 + 6) * beat)
	var notes := []
	for i in 4: hat(band, i * beat, 0.5)
	var t := COUNT_IN
	for turn in 2:
		for n in LINES.size():
			for half in 2:
				var root: int = ROOTS[n][half]
				for q in 4: pluck(band, (t + half * 2 + q * 0.5) * beat, 87.31 * pow(2, root / 12.0), 0.5 * beat, 0.5, 0.35)
			for b in 4:
				if b % 2 == 0: kick(band, (t + b) * beat)
				else: snare(band, (t + b) * beat)
				hat(band, (t + b) * beat, 0.25); hat(band, (t + b + 0.5) * beat, 0.18)
			for note: Array in LINES[n]:
				var pieces := 1 if turn == 0 or note[1] < 1.0 else int(note[1] * 2)
				var long: float = note[1] / pieces
				for p in pieces:
					notes.append([snappedf(t * beat, 0.001), 0 if note[0] < 0 else 1 if note[0] < 4 else 2])
					lead(guitar, t * beat, note[0], long * beat)
					t += long
	notes.append([snappedf(t * beat, 0.001), 1])
	lead(guitar, t * beat, 0, 4 * beat)
	lead(guitar, t * beat, -12, 4 * beat)
	kick(band, t * beat); crash(band, t * beat)
	pluck(band, t * beat, 87.31, 4 * beat, 0.6, 0.35)
	print("%d notes, %.1f seconds" % [notes.size(), guitar.size() / float(RATE)])
	FileAccess.open("res://data/guitar/bridal.json", FileAccess.WRITE).store_string(JSON.stringify({"length": snappedf((t + 5) * beat, 0.001), "notes": notes}))
	save("BGM/Pandule_Song_Guitar", guitar, 0.8)
	save("BGM/Pandule_Song_Band", band, 0.75)


# ---- instruments

func silence(seconds: float) -> PackedFloat32Array:
	var a := PackedFloat32Array()
	a.resize(int(seconds * RATE))
	return a


## A plucked string (Karplus-Strong), with a pick that is as bright as asked.
func pluck(to: PackedFloat32Array, at: float, hz: float, seconds: float, loud: float, bright := 0.6) -> void:
	var n := maxi(2, roundi(RATE / hz))
	var string := PackedFloat32Array()
	string.resize(n)
	var last := 0.0
	for i in n:
		last = lerpf(last, rng.randf_range(-1, 1), bright)
		string[i] = last
	var from := int(at * RATE)
	var count := mini(int(seconds * RATE), to.size() - from)
	for i in count:
		var k := i % n
		var v := string[k]
		string[k] = (v + string[(k + 1) % n]) * 0.4985
		var tail := minf(1.0, (count - i) / 400.0)
		to[from + i] += v * loud * tail


## The electric guitar: the note and its fifth, driven hard.
func lead(to: PackedFloat32Array, at: float, semitones: int, seconds: float) -> void:
	var hz := 349.23 * pow(2, semitones / 12.0)
	var dry := silence(seconds)
	pluck(dry, 0, hz, seconds, 0.9)
	pluck(dry, 0, hz / 2, seconds, 0.6)
	pluck(dry, 0, hz * 0.7492, seconds, 0.35)
	var from := int(at * RATE)
	var smooth := 0.0
	for i in mini(dry.size(), to.size() - from):
		smooth = lerpf(smooth, tanh(dry[i] * 5.0), 0.55)
		to[from + i] += smooth * 0.5


func kick(to: PackedFloat32Array, at: float) -> void:
	hit(to, at, 0.16, func(t: float) -> float: return sin(TAU * (50 * t + 5.0 * (1 - exp(-t * 28)))) * exp(-t * 16) * 0.9)


func snare(to: PackedFloat32Array, at: float) -> void:
	hit(to, at, 0.16, func(t: float) -> float: return (rng.randf_range(-1, 1) * 0.5 + sin(TAU * 190 * t) * 0.35) * exp(-t * 22))


func hat(to: PackedFloat32Array, at: float, loud: float) -> void:
	hit(to, at, 0.05, func(t: float) -> float: return rng.randf_range(-1, 1) * exp(-t * 90) * loud)


func crash(to: PackedFloat32Array, at: float) -> void:
	hit(to, at, 1.8, func(t: float) -> float: return rng.randf_range(-1, 1) * exp(-t * 2.6) * 0.35)


func hit(to: PackedFloat32Array, at: float, seconds: float, wave: Callable) -> void:
	var from := int(at * RATE)
	for i in mini(int(seconds * RATE), to.size() - from): to[from + i] += wave.call(i / float(RATE))


## Three tolls of a big church bell.
func bell() -> void:
	var a := silence(6.5)
	for toll in 3:
		hit(a, toll * 1.5, 3.4, func(t: float) -> float:
			var v := 0.0
			for part: Array in [[0.5, 1.0, 0.9], [1.0, 0.8, 1.2], [1.19, 0.55, 1.5], [1.5, 0.35, 1.9], [2.0, 0.5, 2.2], [2.74, 0.25, 3.5], [3.76, 0.15, 5.0]]:
				v += sin(TAU * 220 * part[0] * t) * part[1] * exp(-t * part[2])
			return v * 0.3)
	save("SE/Wedding_Bell", a, 0.9)


## Two barks: a growly throat that drops in pitch, through a mouth that opens and shuts.
func bark() -> void:
	var a := silence(0.62)
	for n in 2:
		var from := int((0.02 + n * 0.3) * RATE)
		var phase := 0.0
		var low := 0.0; var band := 0.0
		for i in int(0.19 * RATE):
			var t := i / float(RATE)
			var p := t / 0.19
			phase += (430 - 210 * p + 90 * sin(PI * minf(p * 3, 1))) / RATE
			var throat := fmod(phase, 1.0) * 2 - 1 + rng.randf_range(-1, 1) * 0.55
			var f := 2.0 * sin(PI * (650 + 750 * sin(PI * minf(p * 1.6, 1))) / RATE)      # a mouth: a filter that sweeps
			low += f * band
			band += f * (throat - low - 0.28 * band)
			a[from + i] = tanh(band * 1.6) * minf(1, t * 160) * pow(1 - p, 0.7)
	save("SE/Bark", a, 0.9)


func save(file: String, a: PackedFloat32Array, loud: float) -> void:
	var top := 0.001
	for v in a: top = maxf(top, absf(v))
	var bytes := PackedByteArray()
	bytes.resize(a.size() * 2)
	for i in a.size(): bytes.encode_s16(i * 2, int(a[i] / top * loud * 32000))
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.mix_rate = RATE
	wav.data = bytes
	wav.save_to_wav("res://assets/audio/%s.wav" % file)
