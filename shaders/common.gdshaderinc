// Shared lighting for everything in the world. The sky and lamp light stored per block replaces ambient probes, so interiors and caves cost nothing extra.
global uniform vec3 amb_sky; global uniform vec3 amb_ground; global uniform vec3 amb_side; global uniform vec3 sun_dir; global uniform float world_time; global uniform float wet; global uniform float wind; global uniform vec4 cam_pos; global uniform float cave_min; global uniform float sun_vis;
global uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
vec3 lamp_light(vec3 l) { vec3 c = l * l * (1.6 * l + .25); return c * vec3(2.0, 1.78, 1.62); }
float lamp_day(float sky) { return 1. - .86 * clamp((amb_sky.r + amb_sky.g + amb_sky.b) * .75 - .12, 0., 1.) * smoothstep(.45, .95, sky); } // eyes adapt: lamps hardly show in daylight
float sky_curve(float s) { return s * s * (.55 + .45 * s); }
vec3 ambient_at(vec3 n, float sky, vec3 lamp) { float s = sky_curve(sky); vec3 a = n.y > 0. ? mix(amb_side, amb_sky, n.y) : mix(amb_side, amb_ground, -n.y); return a * s + lamp_light(lamp) * lamp_day(sky) + cave_min * vec3(.55, .62, .8) * (.7 + .3 * n.y); }
float ggx(vec3 N, vec3 V, vec3 L, float rough) { vec3 h = normalize(V + L); float a = max(rough * rough, .003), a2 = a * a, nh = max(dot(N, h), 0.), nl = max(dot(N, L), 0.), nv = max(dot(N, V), .05), lh = max(dot(L, h), .1); float d = nh * nh * (a2 - 1.) + 1.; return min(a2 / (4. * 3.14159 * d * d * lh * lh * (rough + .5)) * nl, 24.); }
