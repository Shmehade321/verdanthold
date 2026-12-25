shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, blend_mix;
// Drops live in a box that wraps around the camera, so a few thousand fill the view.
uniform float amount = 0.; uniform float snow = 0.; uniform vec3 tint = vec3(.7, .78, .85); uniform sampler2D roof : filter_nearest, repeat_disable; uniform vec2 roof_o; global uniform float world_time; varying float a; varying flat float ring; varying flat float age;
void vertex() {
	float id = float(INSTANCE_ID); vec3 h = fract(sin(vec3(id * 12.9898, id * 78.233, id * 37.719)) * 43758.5453); vec3 box = vec3(26., 18., 26.); vec3 cam = CAMERA_POSITION_WORLD; float sp = mix(17. + h.x * 5., 1.5 + h.x, snow); vec3 p = h * box; p.y -= world_time * sp; p.x += mix(world_time * 1.2, sin(world_time * .7 + h.y * 40.) * .7, snow);
	p = mod(p - cam, box) - box * .5 + cam; vec3 dir = normalize(mix(vec3(.07, -1., 0.), vec3(0., -1., 0.), snow)); vec3 side = normalize(cross(dir, p - cam)); vec2 s = mix(vec2(.0052, .42), vec2(.028, .028), snow); vec3 v = p + side * VERTEX.x * s.x * 2. + (snow > .5 ? cross(side, normalize(p - cam)) : dir) * VERTEX.y * s.y * 2.;
	float top = texelFetch(roof, ivec2(clamp(floor(p.xz) - roof_o, vec2(0.), vec2(31.))), 0).r; a = (h.z < amount ? 1. : 0.) * (p.y > top ? 1. : 0.) * smoothstep(.6, 2.5, distance(p, cam)); ring = 0.;
	if (INSTANCE_ID % 3 == 0 && snow < .5) { // a third of them land: a ring that opens and fades where a drop hit
		float k = world_time * 2.1 + h.y * 7.; vec2 q = fract(sin(vec2(floor(k) * 12.9 + id * 3.17, floor(k) * 7.23 + id * 5.71)) * 43758.5453); vec2 g = (q - .5) * 20.; g *= .25 + .75 * length(q - .5) * 1.4; vec2 xz = cam.xz + g; float tp = texelFetch(roof, ivec2(clamp(floor(xz) - roof_o, vec2(0.), vec2(31.))), 0).r; age = fract(k); ring = 1.; v = vec3(xz.x, tp + .025, xz.y) + vec3(VERTEX.x, 0., VERTEX.y) * (.03 + .09 * age); a = h.z < amount && tp < cam.y + 2. ? 1. : 0.; }
	VERTEX = v; MODELVIEW_MATRIX = VIEW_MATRIX; if (a < .5) VERTEX = vec3(0., -1e4, 0.);
}
void fragment() { float e = snow > .5 ? smoothstep(.5, .15, length(UV - .5)) * .9 : (1. - abs(UV.x - .5) * 2.) * smoothstep(0., .35, UV.y) * .30; if (ring > .5) { float d = length(UV - .5) * 2.; e = (smoothstep(.22, .0, abs(d - .72)) + smoothstep(.3, 0., d) * (1. - age)) * (1. - age) * .30; } ALBEDO = tint; ALPHA = e; }
