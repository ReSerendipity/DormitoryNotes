shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
instance uniform float pool_strength = 0.0;
uniform vec4 pool_color : source_color = vec4(1.0, 0.88, 0.68, 1.0);

void fragment() {
    vec2 uv = UV - vec2(0.5);
    float d = length(uv) * 2.0;
    float a = smoothstep(1.0, 0.25, d);
    a *= a;
    ALBEDO = pool_color.rgb;
    ALPHA = a * pool_strength;
}
