shader_type spatial;
render_mode world_vertex_coords;

#include "res://shaders/bend.gdshaderinc"

uniform sampler2D heights : filter_nearest, repeat_enable;
uniform sampler2D wet : filter_linear, repeat_enable;
uniform bool show_border = false;
uniform vec3 brush = vec3(0.0); // centre and radius, zero radius hides it

varying vec2 flat_pos;
varying float height;
varying float slope;

float height_at(vec2 cell) {
	return texelFetch(heights, ivec2(mod(cell + 0.5, world_size)), 0).r;
}

void vertex() {
	// The mesh follows the focus in whole cells, so vertices never slide over the terrain.
	vec2 cell = floor(planet_focus) + round(VERTEX.xz);
	vec2 rel = cell - planet_focus;
	height = height_at(cell);
	vec3 n = normalize(vec3(
		height_at(cell - vec2(1.0, 0.0)) - height_at(cell + vec2(1.0, 0.0)),
		2.0,
		height_at(cell - vec2(0.0, 1.0)) - height_at(cell + vec2(0.0, 1.0))));
	mat3 frame = bend_frame(rel);
	VERTEX = bend_point(frame, height);
	NORMAL = frame * n;
	slope = 1.0 - n.y;
	flat_pos = cell;
}

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
	float grain = hash(mod(floor(flat_pos), world_size));
	vec3 sand = vec3(0.76, 0.66, 0.42);
	vec3 grass = mix(vec3(0.22, 0.42, 0.13), vec3(0.32, 0.50, 0.17), grain);
	vec3 rock = mix(vec3(0.36, 0.32, 0.28), vec3(0.44, 0.40, 0.35), grain);
	vec3 snow = vec3(0.92, 0.94, 0.97);
	vec3 c = mix(sand, grass, smoothstep(0.8, 2.0, height));
	c = mix(c, rock, smoothstep(0.14, 0.30, slope));
	c = mix(c, rock, smoothstep(17.0, 21.0, height));
	c = mix(c, snow, smoothstep(24.0, 27.0, height) * (1.0 - smoothstep(0.30, 0.5, slope)));
	c = mix(c, vec3(0.10, 0.20, 0.26), smoothstep(0.0, -7.0, height));
	float dry = 1.0 - smoothstep(0.0, 0.3, texture(wet, (flat_pos + 0.5) / world_size).r);
	vec3 earth = mix(vec3(0.42, 0.29, 0.17), vec3(0.48, 0.34, 0.20), grain);
	c = mix(c, earth, dry * smoothstep(0.6, -0.4, height));
	if (show_border) {
		vec2 edge = abs(mod(flat_pos + world_size * 0.5, world_size) - world_size * 0.5);
		if (min(edge.x, edge.y) < 0.5) {
			c = vec3(0.9, 0.1, 0.1);
		}
	}
	if (brush.z > 0.0) {
		vec2 away = mod(flat_pos - brush.xy + world_size * 0.5, world_size) - world_size * 0.5;
		c = mix(c, vec3(1.0, 0.85, 0.2), 0.8 * (1.0 - smoothstep(0.25, 0.6, abs(length(away) - brush.z))));
	}
	ALBEDO = pow(c, vec3(2.2));
	ROUGHNESS = 0.95;
	SPECULAR = 0.1;
}
