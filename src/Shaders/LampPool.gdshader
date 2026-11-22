shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

instance uniform float pool_strength = 0.0;
uniform vec4 pool_color : source_color = vec4(1.0, 0.88, 0.68, 1.0);

varying float view_fade;

// P15 复核：贴地加色面片一旦落到镜头脚下（gate 机位正下方那盏灯），
// 会变成路面上一块没有灯源的白色椭圆。按“面片中心到相机距离”淡出，
// 3m 内完全收掉、9m 外全强，远处灯池不受影响。
void vertex() {
    vec3 world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    float dist = distance(INV_VIEW_MATRIX[3].xyz, world_pos);
    view_fade = smoothstep(3.0, 9.0, dist);
}

void fragment() {
    vec2 uv = UV - vec2(0.5);
    float d = length(uv) * 2.0;
    float a = smoothstep(1.0, 0.25, d);
    a *= a;
    ALBEDO = pool_color.rgb;
    ALPHA = a * pool_strength * view_fade;
}
