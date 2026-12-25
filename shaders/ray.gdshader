shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
global uniform vec3 sun_dir; global uniform float world_time; global uniform float sun_vis; global uniform vec4 cam_pos;
varying float k;
// A slanted strip of light from the surface into the deep, turned about its own axis to face the camera.
void vertex() {
	vec3 top = (MODEL_MATRIX * vec4(0., 0., 0., 1.)).xyz; float id = float(INSTANCE_ID); vec3 d = normalize(vec3(sun_dir.x * .5, max(sun_dir.y, .35), sun_dir.z * .5)); top.y += .3; float len = 17. + mod(id * 3.7, 9.); float v = UV.y; vec3 p = top - d * len * v; vec3 s = normalize(cross(d, cam_pos.xyz - p)); float w = (.35 + mod(id * 1.9, 1.3)) * (1. + v * 1.3);
	p += s * (UV.x - .5) * w; VERTEX = p; float dist = distance(top.xz, cam_pos.xz); k = (.5 + .5 * sin(world_time * (.5 + mod(id * .37, .5)) + id * 2.1)) * smoothstep(26., 14., dist) * smoothstep(.02, .4, sun_dir.y) * smoothstep(.6, 3.5, distance(p, cam_pos.xyz));
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(p, 1.);
}
void fragment() { float e = sin(UV.x * 3.14159); ALBEDO = vec3(.42, .78, .74) * sun_vis * .09; ALPHA = k * e * e * pow(1. - UV.y, 1.4) * smoothstep(0., .22, UV.y); }
