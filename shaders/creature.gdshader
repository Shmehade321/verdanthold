shader_type spatial;
#include "common.gdshaderinc"
instance uniform vec4 lit = vec4(1., 0., 0., 0.); uniform vec3 patch_col = vec3(.03); uniform float patch_amt = 0.; uniform float fur = 1.; uniform float bump = 0.; instance uniform float seed = 0.; instance uniform vec3 dye = vec3(1.);
varying vec3 lp; varying vec3 ln;
void vertex() { lp = VERTEX; ln = NORMAL; if (bump > 0. && COLOR.a > .5) { float n = texture(noise_tex, VERTEX.xy * 1.1 + VERTEX.z * .7).g; VERTEX += NORMAL * (n - .5) * bump; } }
float tri(vec3 p) { vec3 w = abs(ln); w /= w.x + w.y + w.z; return texture(noise_tex, p.zy).b * w.x + texture(noise_tex, p.xz).b * w.y + texture(noise_tex, p.xy).b * w.z; }
void fragment() {
	bool eye = COLOR.a < .25; vec3 c = COLOR.rgb; float cloth = COLOR.a < .75 ? 1. : 0.; if (!eye) { if (patch_amt > 0. && cloth < .5) { vec3 q = lp * .23 + seed * .37; vec3 w = abs(ln); w /= w.x + w.y + w.z; float n = texture(noise_tex, q.zy).r * w.x + texture(noise_tex, q.xz + .3).r * w.y + texture(noise_tex, q.xy).r * w.z; c = mix(c, patch_col, smoothstep(patch_amt - .015, patch_amt + .015, n)); }
		float f = tri(lp * vec3(3.4, 3.4, 1.5)); float g = tri(lp * vec3(9., 9., 3.)); c *= mix(1., .62 + f * .45 + g * .32, fur); if (cloth > .5) c *= dye; }
	ALBEDO = c; ROUGHNESS = eye ? .08 : .86; SPECULAR = eye ? .6 : .25; vec3 wn = (INV_VIEW_MATRIX * vec4(NORMAL, 0.)).xyz; if (!eye && fur > 0.) { float h = tri(lp * vec3(7., 7., 2.5)); vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX); float hx = dFdx(h), hy = dFdy(h); vec3 r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); vec3 sg = sign(det) * (hx * r1 + hy * r2); float k = .012 * fur * smoothstep(14., 3., -VERTEX.z); NORMAL = normalize(abs(det) * NORMAL - k * sg); }
	IRRADIANCE = vec4(ambient_at(wn, lit.x, lit.gba), 1.); float s = sky_curve(lit.x); RADIANCE = vec4(vec3(0.), 1. - s * .999); BACKLIGHT = c * .08;
}
void light() { float gate = smoothstep(.03, .4, lit.x); float nl = dot(NORMAL, LIGHT); vec3 c = LIGHT_COLOR * ATTENUATION * gate; DIFFUSE_LIGHT += c * clamp(nl * .9 + .1, 0., 1.) / PI; float rim = pow(1. - clamp(dot(NORMAL, VIEW), 0., 1.), 4.) * clamp(nl + .4, 0., 1.); DIFFUSE_LIGHT += c * rim * .12; SPECULAR_LIGHT += c * .04 * ggx(NORMAL, VIEW, LIGHT, ROUGHNESS) * SPECULAR_AMOUNT / PI; }
