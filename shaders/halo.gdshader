shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
instance uniform vec3 glow = vec3(0.); uniform float core = .16; global uniform float sun_vis; global uniform vec4 cam_pos;
void vertex() { vec3 o = (MODEL_MATRIX * vec4(0., 0., 0., 1.)).xyz; vec4 v = VIEW_MATRIX * vec4(o, 1.); float d = length(v.xyz); v.xy += VERTEX.xy * (1. + d * .012); v.xyz *= max(0., 1. - .45 / max(d, .5)); POSITION = PROJECTION_MATRIX * v; }
void fragment() { float r = length(UV * 2. - 1.); float c = smoothstep(core, core * .4, r) * 2.4 + pow(max(0., 1. - r), 3.) * .42; ALBEDO = glow * c * mix(1., .12, clamp(sun_vis, 0., 1.)); }
