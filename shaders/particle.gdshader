shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, blend_mix;
varying flat vec4 col; varying flat float kind;
void vertex() { kind = floor(COLOR.a + .0001); col = vec4(COLOR.rgb, fract(COLOR.a)); }
void fragment() { float d = length(UV - .5) * 2.; ALBEDO = kind > 2.5 ? col.rgb * 5. : col.rgb; ALPHA = kind < .5 ? 1. : kind < 1.5 ? col.a * smoothstep(1., .5, d) : col.a * smoothstep(1., .1, d) ; }
