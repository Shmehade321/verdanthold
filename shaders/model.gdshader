shader_type spatial;
render_mode cull_disabled;
#include "common.gdshaderinc"
uniform sampler2D tex_a : source_color, repeat_enable, filter_linear_mipmap_anisotropic; uniform sampler2D tex_n : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic; uniform sampler2D tex_orm : repeat_enable, filter_linear_mipmap_anisotropic; uniform float cut = 0.; uniform vec4 tint = vec4(1.); uniform float normal_amt = 1.;
instance uniform vec4 lit = vec4(1., 0., 0., 0.); instance uniform float ghost = 0.; instance uniform vec3 glow = vec3(0.); instance uniform vec3 dye = vec3(1.);
void fragment() {
	vec4 a = texture(tex_a, UV); if (cut > 0. && a.a < cut) discard; if (ghost > 0. && fract((FRAGCOORD.x + FRAGCOORD.y) * .25) < .5) discard; vec3 o = texture(tex_orm, UV).rgb; ALBEDO = a.rgb * tint.rgb * dye * mix(vec3(1.), ghost > 1.5 ? vec3(1.6, .35, .3) : vec3(.7, 1.25, 1.35), min(ghost, 1.)); { float m = max(ALBEDO.r, max(ALBEDO.g, ALBEDO.b)); if (m > .55 && o.b < .5) ALBEDO *= (.55 + (m - .55) * .38) / m; } ROUGHNESS = clamp(o.g, .05, 1.); METALLIC = o.b; SPECULAR = .45; NORMAL_MAP = texture(tex_n, UV).rgb; NORMAL_MAP_DEPTH = normal_amt; vec3 wn = (INV_VIEW_MATRIX * vec4(NORMAL, 0.)).xyz; AO = o.r; AO_LIGHT_AFFECT = .2;
	IRRADIANCE = vec4(ambient_at(wn, lit.x, lit.gba), 1.); float s = sky_curve(lit.x); RADIANCE = vec4(ambient_at((INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL), 0.)).xyz, lit.x, lit.gba) * .8, 1. - s * .999); EMISSION = a.rgb * glow + (ghost > 0. ? ALBEDO * .25 : vec3(0.));
}
void light() { float gate = LIGHT_IS_DIRECTIONAL ? smoothstep(.03, .4, lit.x) : 1.; vec3 c = LIGHT_COLOR * ATTENUATION * gate; DIFFUSE_LIGHT += c * clamp(dot(NORMAL, LIGHT), 0., 1.) / PI * (1. - METALLIC); vec3 f0 = mix(vec3(.04), ALBEDO, METALLIC); SPECULAR_LIGHT += c * f0 * ggx(NORMAL, VIEW, LIGHT, ROUGHNESS) * SPECULAR_AMOUNT / PI; }
