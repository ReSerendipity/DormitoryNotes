shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

instance uniform float pool_strength = 0.0;
// V4b B4：per-lamp 色温（暖→冷），由 DayNightLighting 按灯序号确定性写回；默认不偏色。
instance uniform vec3 pool_tint = vec3(1.0);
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
    // V4b B4：同心双环衰减——窄亮核 + 宽晕。原来单层平滑渐隐读起来就是一块圆斑，
    // 现在中心有核、外圈有晕，远看有层次。权重和 = 1.0，中心峰值不超过原口径，
    // 避免多个加色面片叠加把路面推过曝（17/15 机位复核）。
    float core = smoothstep(0.42, 0.0, d);
    core *= core;
    float halo = smoothstep(1.0, 0.28, d);
    halo *= halo;
    float a = core * 0.66 + halo * 0.34;
    ALBEDO = pool_color.rgb * pool_tint;
    ALPHA = a * pool_strength * view_fade;
}
