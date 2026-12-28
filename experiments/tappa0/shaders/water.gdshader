shader_type spatial;
render_mode world_vertex_coords;

#include "res://shaders/bend.gdshaderinc"

uniform sampler2D heights : filter_linear, repeat_enable;
uniform sampler2D wet : filter_linear, repeat_enable;

varying vec2 flat_pos;
varying vec3 world_up;
varying vec3 east;
varying vec3 south;

void vertex() {
	vec2 cell = floor(planet_focus) + VERTEX.xz;
	mat3 frame = bend_frame(cell - planet_focus);
	VERTEX = bend_point(frame, 0.0);
	NORMAL = frame[1];
	world_up = frame[1];
	east = frame[0];
	south = frame[2];
	flat_pos = cell;
}

void fragment() {
	if (texture(wet, (flat_pos + 0.5) / world_size).r < 0.01) {
		discard;
	}
	// Whole wave counts across the world keep the ripples seamless at the border.
	vec2 p = flat_pos * TAU / world_size;
	float wx = cos(p.x * 60.0 + p.y * 25.0 + TIME * 1.3) + cos(p.x * 97.0 - p.y * 41.0 - TIME * 1.7);
	float wz = cos(p.y * 66.0 - p.x * 31.0 + TIME * 1.1) + cos(p.y * 103.0 + p.x * 37.0 - TIME * 1.9);
	vec3 n = normalize(world_up + (east * wx + south * wz) * 0.035);
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	float depth = -texture(heights, (flat_pos + 0.5) / world_size).r;
	ALBEDO = mix(vec3(0.16, 0.50, 0.55), vec3(0.03, 0.16, 0.32), smoothstep(0.0, 6.0, depth));
	ALPHA = mix(0.55, 0.93, smoothstep(0.0, 5.0, depth));
	ROUGHNESS = 0.18;
	SPECULAR = 0.5;
}
