shader_type spatial;
render_mode cull_disabled, specular_disabled;
#include "common.gdshaderinc"
uniform sampler2DArray tex : source_color, repeat_disable, filter_linear_mipmap_anisotropic; uniform float fade_end = 0.; uniform float cut = .42;
varying vec4 lit; varying flat float layer; varying flat float tintv; varying flat float shade; varying vec3 wn; varying float up; varying flat float grassy;
void vertex() {
	ivec4 c = ivec4(CUSTOM0 * 255. + .5); layer = float(c.r); vec2 nn = CUSTOM0.gb * 2. - 1.; wn = normalize(vec3(nn.x, sqrt(max(.02, 1. - dot(nn, nn))), nn.y)); lit = CUSTOM1;
	vec2 id = floor(UV * .5); tintv = id.x / 63.; shade = id.y / 31.; UV = UV - id * 2.; up = 1. - UV.y; vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; lit.x = sea_sky(lit.x, wp.y); float sw = CUSTOM0.a; grassy = sw > .25 || up < .5 && sw < .01 ? 1. : 0.;
	float g = texture(noise_tex, wp.xz / 70. + world_time * vec2(.021, .013)).r; float s = sw * wind * (g * 1.6 - .25); float f = sin(world_time * 2.3 + wp.x * .8 + wp.z * .6 + wp.y * .5) * .35 + sin(world_time * 5.1 + wp.x * 2.3 - wp.z * 1.9) * .12; VERTEX += vec3(s * .55 + f * sw * wind * .22, -s * s * .12, s * .32 + f * sw * wind * .15);
	if (fade_end > 0.) { float d = distance(wp, cam_pos.xyz); VERTEX.y -= up * smoothstep(fade_end * .55, fade_end, d) * .62; }
	NORMAL = wn;
}
vec3 leaf_tint(float t) { return t < .5 ? mix(vec3(.80, .95, .95), vec3(1.0, 1.0, .92), t * 2.) : mix(vec3(1.0, 1.0, .92), vec3(1.35, 1.12, .62), t * 2. - 1.); }
void fragment() {
	vec4 a = texture(tex, vec3(UV, layer)); ALPHA = a.a; ALPHA_SCISSOR_THRESHOLD = cut; a.rgb = mix(vec3(dot(a.rgb, vec3(.3, .6, .1))), a.rgb, .86) * vec3(.86, .80, .86); vec3 al = a.rgb * shade * leaf_tint(tintv); if (fade_end <= 0. && tintv < .19) { float sn = smoothstep(.62, .92, up * .40 + wn.y * .34 + dot(a.rgb, vec3(1.3)) + fract(shade * 97.) * .22); al = mix(al, vec3(.56, .60, .66), sn * .82); } if (fade_end > 0.) al *= mix(vec3(2.0, 1.95, 1.75), vec3(2.55, 2.4, 1.9), up); else if (grassy > .5) al *= mix(1.5, 1.85, up); al *= mix(1., 1. - wet * .25, lit.x); ALBEDO = al; ROUGHNESS = .8; NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.)).xyz); IRRADIANCE = vec4(ambient_at(wn, pow(lit.x, .7), lit.gba) * mix(.72 + .28 * up, 1., step(.001, fade_end)), 1.); RADIANCE = vec4(0., 0., 0., 1.); BACKLIGHT = al;
}
void light() { float gate = LIGHT_IS_DIRECTIONAL ? smoothstep(.03, .4, lit.x) : 1.; float nl = dot(NORMAL, LIGHT); float back = pow(clamp(dot(-VIEW, LIGHT) * .5 + .5, 0., 1.), 3.) * .9; DIFFUSE_LIGHT += LIGHT_COLOR * ATTENUATION * gate * (clamp(nl * .7 + .3, 0., 1.) * .8 + back * vec3(1.05, 1.05, .6) * .6) / PI; }
