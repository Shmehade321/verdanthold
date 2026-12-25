shader_type spatial;
render_mode cull_back;
#include "common.gdshaderinc"
uniform sampler2DArray tex_a : source_color, repeat_enable, filter_linear_mipmap_anisotropic; uniform sampler2DArray tex_n : repeat_enable, filter_linear_mipmap_anisotropic; uniform sampler2D table : repeat_disable, filter_nearest; uniform int quality = 2; uniform float mat_count = 512.;
varying vec3 lp; varying vec3 wp; varying vec4 lit; varying float vao; varying flat vec4 m0; varying flat vec4 m1; varying flat vec4 m2; varying flat int face; varying flat int rot; varying float tintv; varying flat float curved;
const vec3 FN[6] = {vec3(1,0,0),vec3(-1,0,0),vec3(0,1,0),vec3(0,-1,0),vec3(0,0,1),vec3(0,0,-1)}; const vec3 FT[6] = {vec3(0,0,-1),vec3(0,0,1),vec3(1,0,0),vec3(1,0,0),vec3(1,0,0),vec3(-1,0,0)}; const vec3 FU[6] = {vec3(0,1,0),vec3(0,1,0),vec3(0,0,-1),vec3(0,0,1),vec3(0,1,0),vec3(0,1,0)};
void vertex() {
	ivec4 c = ivec4(CUSTOM0 * 255. + .5); int id = c.r + (c.g & 15) * 256; face = (c.g >> 4) & 7; rot = c.g >> 7; vao = CUSTOM0.b; tintv = c.a < 128 ? float(c.a) / 63. : .5; curved = c.a >= 128 ? float(c.a - 128) : -1.; lit = CUSTOM1;
	m0 = texelFetch(table, ivec2(0, id), 0); m1 = texelFetch(table, ivec2(1, id), 0); m2 = texelFetch(table, ivec2(2, id), 0); lp = VERTEX; wp = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; lit.x = sea_sky(lit.x, wp.y); NORMAL = FN[face]; TANGENT = FT[face]; BINORMAL = FU[face];
}
vec3 biome_tint(float t) { return t < .5 ? mix(vec3(.80, .96, .92), vec3(1.0, 1.0, .92), t * 2.) : mix(vec3(1.0, 1.0, .92), vec3(1.42, 1.13, .62), t * 2. - 1.); }
void fragment() {
	vec3 N = FN[face], T = FT[face], U = FU[face]; if (rot == 1) { vec3 q = T; T = U; U = -q; }
	float dist = length(VERTEX); vec2 uv = vec2(dot(T, lp), -dot(U, lp)) / m0.y; float layer = m0.x; vec2 uw = vec2(dot(FT[face], wp), dot(FU[face], wp));
	vec4 a = texture(tex_a, vec3(uv, layer)); vec4 n = texture(tex_n, vec3(uv, layer)); vec3 tint = m1.rgb;
	float macro = texture(noise_tex, uw / 47.).r + texture(noise_tex, uw.yx / 13.).g - 1.;
	if (m2.w > .5) { // natural ground: fade in a larger copy with distance so the pattern never lines up
		float k = smoothstep(10., 60., dist) * .6; vec4 b = texture(tex_a, vec3(uv.yx * .23 + .37, layer)); a.rgb = mix(a.rgb, b.rgb, k); a.rgb *= 1. + macro * .38; }
	else a.rgb *= 1. + macro * .10;
	if (m2.x >= 0. && face != 3) { // grass, snow or leaves hanging over the edge
		float e = texture(noise_tex, vec2(uw.x * .37, floor(wp.y - .01) * .13)).g * .6 + texture(noise_tex, vec2(uw.x * 1.7, 0.)).r * .4; float h = 1. - fract(wp.y - .0005); float edge = m1.w > .5 ? .42 + e * .72 + a.a * .05 : .16 + e * .40 + a.a * .05; float k = smoothstep(edge, edge - .035, h);
		vec4 o = texture(tex_a, vec3(uw * vec2(.5, -.5), m2.x)); if (m1.w > .5) o.rgb *= biome_tint(tintv); vec4 on = texture(tex_n, vec3(uw * vec2(.5, -.5), m2.x)); a.rgb *= mix(1., .55, smoothstep(edge + .16, edge, h) * (1. - k)); a = mix(a, o, k); n = mix(n, on, k); }
	else if (m1.w > .5 && face == 2) tint *= biome_tint(tintv) * mix(vec3(1.), vec3(1.12, 1.02, .75), clamp(macro * 1.6, 0., .7));
	vec3 nt = vec3(n.xy * 2. - 1., 0.); nt.xy *= m2.z * smoothstep(90., 20., dist); nt.z = sqrt(max(0.05, 1. - dot(nt.xy, nt.xy)));
	if (curved >= 8.) { float q = curved - 8., az = mod(q, 15.) * .4188790, el = (floor(q / 15.) + .5) * .3926991; N = vec3(cos(az) * sin(el), cos(el), sin(az) * sin(el)); }
	else if (curved >= 0.) { float t = curved * .785398; vec2 cs = vec2(cos(t), sin(t)); bool f23 = (face >> 1) == 1; N = rot == 0 && !f23 ? vec3(cs.x, 0., cs.y) : (rot == 1 && face >= 2 ? vec3(0., cs.x, cs.y) : vec3(cs.x, cs.y, 0.)); }
	vec3 wn = normalize(T * nt.x + U * nt.y + N * nt.z); float rough = clamp(n.b * m2.y, .04, 1.); vec3 al = a.rgb * tint; { float m = max(al.r, max(al.g, al.b)); if (m > .55 && m0.z < .5) al *= (.55 + (m - .55) * .38) / m; } float spec = .5;
	float sky = lit.x; float w = wet * smoothstep(.75, .95, sky) * (.35 + .65 * max(N.y, 0.)); if (w > .001) { float pud = N.y > .5 ? smoothstep(.45, .7, texture(noise_tex, wp.xz / 19.).r + (1. - a.a) * .25 - .1) * w * (m1.w > .5 ? 0. : m2.w > .5 ? .55 : 1.) : 0.; float grassk = m1.w > .5 && face == 2 ? .35 : 1.; w *= grassk; al *= mix(1., .62, w * (1. - m0.z)); rough = mix(rough, mix(.42, .06, pud), w); wn = normalize(mix(wn, N, pud * .92)); }
	float fd = smoothstep(12., 60., dist) * (1. - m0.z); if (m2.w > .5 || N.y > .5) rough = mix(rough, max(rough, .94), fd * (1. - w * .7)); spec *= 1. - .75 * fd * (1. - w * .7);
	NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.)).xyz); ALBEDO = clamp(al, 0., 1.); ROUGHNESS = rough; METALLIC = m0.z; SPECULAR = spec * mix(.9 * (1. - rough * .72), .9, m0.z); float occ = n.a * vao; AO = occ; AO_LIGHT_AFFECT = .25;
	IRRADIANCE = vec4(ambient_at(wn, sky, lit.gba), 1.); float s = sky_curve(sky); RADIANCE = vec4(amb_side * .0 + lamp_light(lit.gba) * lamp_day(sky) * .35, 1. - s * .999); if (m0.w > 0.) EMISSION = al * al * m0.w * (curved < 0. ? 1. : 1.);
}
void light() {
	float gate = LIGHT_IS_DIRECTIONAL ? smoothstep(.03, .4, lit.x) : 1.; float nl = clamp(dot(NORMAL, LIGHT), 0., 1.); if (!LIGHT_IS_DIRECTIONAL) nl = nl * .68 + .32; vec3 c = LIGHT_COLOR * ATTENUATION * gate * (LIGHT_IS_DIRECTIONAL ? caustic(wp) : 1.); DIFFUSE_LIGHT += c * nl / PI * (1. - METALLIC); vec3 f0 = mix(vec3(.04), ALBEDO, METALLIC); SPECULAR_LIGHT += c * f0 * ggx(NORMAL, VIEW, LIGHT, ROUGHNESS) * SPECULAR_AMOUNT / PI;
}
