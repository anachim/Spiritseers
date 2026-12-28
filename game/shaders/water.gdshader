shader_type spatial;
render_mode world_vertex_coords;

#include "res://shaders/bend.gdshaderinc"

uniform sampler2D heights : filter_nearest, repeat_enable;
uniform sampler2D wet : filter_nearest, repeat_enable; // level in metres, and one where wet
uniform sampler2D wet_smooth : filter_linear, repeat_enable;

varying vec2 flat_pos;
varying float level;
varying float fall;
varying float depth;
varying vec3 world_up;
varying vec3 east;
varying vec3 south;

vec2 water_at(vec2 cell) {
	return texelFetch(wet, ivec2(mod(cell + 0.5, world_size)), 0).rg;
}

// Dry corners dip under the ground, so the surface meets the shore without a visible edge.
float level_at(vec2 cell) {
	vec2 here = water_at(cell);
	if (here.g > 0.5) {
		return here.r;
	}
	float best = -1000.0;
	for (int z = -1; z <= 1; z++) {
		for (int x = -1; x <= 1; x++) {
			best = max(best, water_at(cell + vec2(float(x), float(z))).r);
		}
	}
	return min(best, texelFetch(heights, ivec2(mod(cell + 0.5, world_size)), 0).r - 0.05);
}

void vertex() {
	vec2 cell = floor(planet_focus) + round(VERTEX.xz);
	mat3 frame = bend_frame(cell - planet_focus);
	level = level_at(cell);
	depth = max(level - texelFetch(heights, ivec2(mod(cell + 0.5, world_size)), 0).r, -0.05);
	vec2 slope = vec2(0.0);
	if (level > -500.0) {
		slope = vec2(
			level_at(cell + vec2(1.0, 0.0)) - level_at(cell - vec2(1.0, 0.0)),
			level_at(cell + vec2(0.0, 1.0)) - level_at(cell - vec2(0.0, 1.0))) * 0.5;
		slope = clamp(slope, vec2(-3.0), vec2(3.0));
	}
	fall = length(slope);
	VERTEX = bend_point(frame, max(level, -12.0));
	world_up = frame * normalize(vec3(-slope.x, 1.0, -slope.y));
	NORMAL = world_up;
	east = frame[0];
	south = frame[2];
	flat_pos = cell;
}

void fragment() {
	vec2 uv = (flat_pos + 0.5) / world_size;
	if (texture(wet_smooth, uv).g < 0.01) {
		discard;
	}
	// Whole wave counts across the world keep the ripples seamless at the border.
	vec2 p = flat_pos * TAU / world_size;
	float wx = cos(p.x * 60.0 + p.y * 25.0 + TIME * 1.3) + cos(p.x * 97.0 - p.y * 41.0 - TIME * 1.7);
	float wz = cos(p.y * 66.0 - p.x * 31.0 + TIME * 1.1) + cos(p.y * 103.0 + p.x * 37.0 - TIME * 1.9);
	vec3 n = normalize(world_up + (east * wx + south * wz) * 0.035);
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	// Steep water breaks into foam that runs downhill.
	float streaks = 0.5 + 0.5 * sin(level * 5.0 + TIME * 9.0 + sin(flat_pos.x * 2.3 + flat_pos.y * 1.7) * 2.0);
	float foam = smoothstep(0.4, 1.3, fall) * 0.85 * mix(0.7, 1.0, streaks);
	vec3 c = mix(vec3(0.10, 0.42, 0.55), vec3(0.03, 0.16, 0.32), smoothstep(0.0, 6.0, depth));
	ALBEDO = mix(c, vec3(0.85, 0.93, 0.97), foam);
	ALPHA = max(mix(0.72, 0.93, smoothstep(0.0, 5.0, depth)), foam * 0.95);
	// A film on the ground is barely wet, and fading it also softens the banks.
	ALPHA *= smoothstep(-0.02, 0.04, depth);
	ROUGHNESS = mix(0.18, 0.7, foam);
	SPECULAR = 0.5;
}
