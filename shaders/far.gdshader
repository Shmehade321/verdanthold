shader_type spatial;
render_mode cull_disabled, shadows_disabled;
#include "common.gdshaderinc"
// Land and sea beyond the loaded columns. Where a real column stands, this is cut away.
uniform sampler2D mask : filter_nearest, repeat_enable; uniform vec2 centre; uniform bool sea = false; global uniform vec3 fog_col; varying vec3 wp; varying vec3 wn;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; wn = NORMAL; }
void fragment() {
	vec2 cell = floor(wp.xz / 32.); if (all(lessThan(abs(cell - centre), vec2(31.))) && texelFetch(mask, ivec2(mod(cell, 64.)), 0).r > .5) discard;
	float d = distance(wp.xz, cam_pos.xz), k = smoothstep(850., 1500., d); vec3 n = normalize(wn), c, e = vec3(0.); vec3 v = normalize(cam_pos.xyz - wp);
	if (sea) { float g = texture(noise_tex, wp.xz / 190. + world_time * .002).r + texture(noise_tex, wp.zx / 61.).g - 1.; float F = .02 + .98 * pow(1. - clamp(v.y + .05 + g * .03, 0., 1.), 5.); c = vec3(0.); vec3 body = vec3(.012, .062, .070) * (amb_sky * 1.5 + max(sun_dir.y, 0.) * sun_vis * vec3(.7, .68, .6)) * 2.2 * (1. + g * .25); e = body * (1. - F) + mix(amb_side, amb_sky, .35) * .9 * F; }
	else { float g = texture(noise_tex, wp.xz / 53.).r + texture(noise_tex, wp.zx / 17.).g - 1.; c = COLOR.rgb * (1. + g * .5 * smoothstep(1500., 300., d)); }
	ALBEDO = c * (1. - k); EMISSION = mix(e, fog_col, k); ROUGHNESS = 1.; SPECULAR = 0.; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.)).xyz);
	IRRADIANCE = vec4(ambient_at(n, 1., vec3(0.)), 1.); RADIANCE = vec4(0., 0., 0., 1.);
}
void light() { DIFFUSE_LIGHT += LIGHT_COLOR * ATTENUATION * clamp(dot(NORMAL, LIGHT), 0., 1.) / PI; }
