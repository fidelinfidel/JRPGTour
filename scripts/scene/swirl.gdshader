shader_type canvas_item;
// EarthBound's battle backgrounds: stripes bent by a wave that runs down the screen line by line, with colours that go round.

uniform float amount = 0.0;    // 0 unseen, 1 all there
uniform float clock = 0.0;     // seconds

void fragment() {
	vec2 p = floor(UV * vec2(272.0, 208.0));
	float wave = 28.0 * sin(p.y * TAU / 112.0 + clock * 1.7) * (1.0 + 0.35 * sin(clock * 0.6));
	wave += 5.0 * sin(p.y * TAU / 41.0 - clock * 2.3);
	float x = mod(p.x + wave + clock * 9.0, 16.0);
	vec3 color = vec3(0.0);
	if (x < 5.0) {
		float turn = floor(x) / 5.0 + clock * 0.35 + p.y / 320.0;
		color = mix(vec3(0.87, 0.20, 0.50), vec3(0.50, 0.32, 0.78), 0.5 + 0.5 * sin(turn * TAU));
	}
	COLOR = vec4(color, amount);
}
