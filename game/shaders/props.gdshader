shader_type spatial;
render_mode world_vertex_coords;

#include "res://shaders/bend.gdshaderinc"

uniform bool glow = false;
uniform float size = 1.0;

void vertex() {
	// White parts take the instance colour; above one, everything does.
	if (INSTANCE_CUSTOM.a > 1.5 || min(COLOR.r, min(COLOR.g, COLOR.b)) > 0.99) {
		COLOR.rgb *= INSTANCE_CUSTOM.rgb;
	}
	// The instance origin is a flat world position; each object bends as a rigid body.
	vec3 origin = MODEL_MATRIX[3].xyz;
	vec3 local = (VERTEX - origin) * size;
	mat3 frame = bend_frame(wrap_rel(origin.xz));
	VERTEX = bend_point(frame, origin.y) + frame * local;
	NORMAL = frame * NORMAL;
}

void fragment() {
	ALBEDO = pow(COLOR.rgb, vec3(2.2));
	ROUGHNESS = 0.9;
	SPECULAR = 0.1;
	EMISSION = glow ? COLOR.rgb : vec3(0.0);
}
