shader_type spatial;
#include "common.gdshaderinc"
instance uniform vec4 lit = vec4(1., 0., 0., 0.); uniform vec3 patch_col = vec3(.03); uniform float patch_amt = 0.; uniform float fur = 1.; uniform float bump = 0.; instance uniform float seed = 0.; instance uniform vec3 dye = vec3(1.);
uniform float gloss = 0.; uniform float face = 0.; uniform float pleat = 0.; uniform vec3 iris = vec3(.05, .03, .02); uniform vec3 hair = vec3(.05);
varying vec3 lp; varying vec3 ln;
void vertex() { lp = CUSTOM0.xyz; if (dot(lp, lp) < 1e-9) lp = VERTEX; ln = NORMAL; if (bump > 0. && COLOR.a > .5) { float n = texture(noise_tex, lp.xy * 1.1 + lp.z * .7).g; VERTEX += NORMAL * (n - .5) * bump; } }
float tri(vec3 p) { vec3 w = abs(ln); w /= w.x + w.y + w.z; return texture(noise_tex, p.zy).b * w.x + texture(noise_tex, p.xz).b * w.y + texture(noise_tex, p.xy).b * w.z; }
void fragment() {
	bool eye = COLOR.a < .25; vec3 c = COLOR.rgb; float cloth = COLOR.a < .75 ? 1. : 0.; if (!eye) { if (patch_amt > 0. && cloth < .5) { vec3 q = lp * .23 + seed * .37; vec3 w = abs(ln); w /= w.x + w.y + w.z; float n = texture(noise_tex, q.zy).r * w.x + texture(noise_tex, q.xz + .3).r * w.y + texture(noise_tex, q.xy).r * w.z; c = mix(c, patch_col, smoothstep(patch_amt - .015, patch_amt + .015, n)); }
		float f = tri(lp * vec3(3.4, 3.4, 1.5)); float g = tri(lp * vec3(9., 9., 3.)); c *= mix(1., .62 + f * .45 + g * .32, fur); if (cloth > .5) c *= dye; }
	if (!eye) c = pow(c, vec3(1.18)) * .74;
	if (pleat > 0. && cloth > .5 && lp.y < .93 && lp.y > .24 && abs(ln.y) < .8) { float an = atan(lp.x, lp.z); float w = sin(an * 13. + sin(an * 5. + lp.y * 2.) * 1.3); c *= 1. - pleat * (.5 + .5 * w) * smoothstep(.93, .60, lp.y); }
	if (face > .5 && cloth > .5 && lp.z > .03 && lp.y > .96 && lp.y < 1.405) { // shirt front: a placket, buttons and a pocket
		float x = abs(lp.x); c *= 1. - .35 * smoothstep(.0022, .0008, abs(x - .013)); float by = abs(fract(lp.y * 13.) - .5) / 13.; c = mix(c, vec3(.55, .50, .42), smoothstep(.0062, .0050, length(vec2(x, by))));
		vec2 pk = abs(lp.xy - vec2(.075, 1.255)) - vec2(.030, .034); float pd = max(pk.x, pk.y); c *= 1. - .35 * smoothstep(.0022, .0006, abs(pd)); }
	if (face > .5 && lp.y > 1.5 && lp.z > .035) { // eyes, brows and mouth, painted on the resting shape
		vec2 q = vec2(abs(lp.x), lp.y - 1.5); float aa = max(fwidth(q.y), .0003) * .8; vec3 lip = mix(c, vec3(.32, .09, .07), .55);
		vec2 e = q - vec2(.0300, .1035); float lid = .0072 - e.x * e.x * 42.; float open = smoothstep(-aa, aa, lid - abs(e.y + .0004));
		c *= 1. - .30 * smoothstep(.022, .004, length(e * vec2(.8, 1.2))) * (1. - open);
		vec3 ball = vec3(.60, .57, .54) * (.72 + .28 * smoothstep(.007, -.003, e.y)); float d = length(e - vec2(-.0006, .0004)); ball = mix(ball, iris * 1.5, smoothstep(.0062 + aa, .0062 - aa, d)); ball = mix(ball, vec3(.004), smoothstep(.0029 + aa, .0029 - aa, d)); ball += vec3(.8) * smoothstep(.0014 + aa, .0014 - aa, length(e - vec2(.0018, .0026)));
		c = mix(c, ball, open); c = mix(c, vec3(.018, .011, .008), smoothstep(.0013 + aa, .0013 - aa, abs(e.y - lid)) * step(-.002, e.y) * step(abs(e.x), .0145));
		vec2 b = q - vec2(.0305, .1240 - pow(abs(q.x - .028), 2.) * 9.); c = mix(c, hair, smoothstep(.0030 + aa, .0022 - aa, abs(b.y) + abs(b.x) * .05) * smoothstep(.0170, .0140, abs(b.x)) * .85);
		vec2 m = q - vec2(0., .0445 + q.x * q.x * 6.); float mw = smoothstep(.0215, .0175, m.x); c = mix(c, lip, smoothstep(.0062, .0040, abs(m.y) + m.x * .13) * mw); c = mix(c, lip * .22, smoothstep(.0009 + aa, .0009 - aa, abs(m.y - .0006)) * mw);
		c *= 1. - .45 * smoothstep(.0045, .002, length((q - vec2(.0065, .0625)) * vec2(1., 1.4)));
		if (face > 1.5) { float bd = smoothstep(.062, .030, q.y - q.x * .22) + smoothstep(.0035, .001, abs(q.y - .0555 + q.x * .25)) * smoothstep(.026, .020, q.x); bd *= smoothstep(.0055, .0075, abs(m.y) + max(0., m.x - .018)); c = mix(c, hair, clamp(bd, 0., 1.) * .85); }
	} ALBEDO = c; ROUGHNESS = eye ? .08 : mix(.86, .16, gloss); SPECULAR = eye ? .6 : mix(.25, .5, gloss); vec3 wn = (INV_VIEW_MATRIX * vec4(NORMAL, 0.)).xyz; if (!eye && fur > 0.) { float h = tri(lp * vec3(7., 7., 2.5)); vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX); float hx = dFdx(h), hy = dFdy(h); vec3 r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); vec3 sg = sign(det) * (hx * r1 + hy * r2); float k = .012 * fur * min(1., fur * 1.6) * smoothstep(14., 3., -VERTEX.z); NORMAL = normalize(abs(det) * NORMAL - k * sg); }
	IRRADIANCE = vec4(ambient_at(wn, lit.x, lit.gba), 1.); float s = sky_curve(lit.x); RADIANCE = vec4(vec3(0.), 1. - s * .999); BACKLIGHT = c * .08;
}
void light() { float gate = LIGHT_IS_DIRECTIONAL ? smoothstep(.03, .4, lit.x) : 1.; float nl = dot(NORMAL, LIGHT); vec3 c = LIGHT_COLOR * ATTENUATION * gate; DIFFUSE_LIGHT += c * clamp(nl * .9 + .1, 0., 1.) / PI; float rim = pow(1. - clamp(dot(NORMAL, VIEW), 0., 1.), 4.) * clamp(nl + .4, 0., 1.); DIFFUSE_LIGHT += c * rim * .12; SPECULAR_LIGHT += c * .04 * ggx(NORMAL, VIEW, LIGHT, ROUGHNESS) * SPECULAR_AMOUNT / PI; }
