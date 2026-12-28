// Bends the flat, wrapping world into a sphere centred under the camera focus.
// Must stay in sync with PlanetView.cs, which holds the inverse used for picking.
global uniform vec2 planet_focus;
global uniform float planet_radius;
global uniform float world_size;

// Offset from the focus to the nearest copy of a flat position.
vec2 wrap_rel(vec2 p) {
	return mod(p - planet_focus + world_size * 0.5, world_size) - world_size * 0.5;
}

// Rotation that carries the flat axes to the bent surface at this offset.
mat3 bend_frame(vec2 rel) {
	float d = length(rel);
	vec2 u = d > 0.0001 ? rel / d : vec2(1.0, 0.0);
	float a = d / planet_radius;
	vec3 up = vec3(u.x * sin(a), cos(a), u.y * sin(a));
	vec3 t = vec3(u.x * cos(a), -sin(a), u.y * cos(a));
	vec3 p = vec3(-u.y, 0.0, u.x);
	return mat3(t * u.x - p * u.y, up, t * u.y + p * u.x);
}

vec3 bend_point(mat3 frame, float height) {
	return frame[1] * (planet_radius + height) - vec3(0.0, planet_radius, 0.0);
}
