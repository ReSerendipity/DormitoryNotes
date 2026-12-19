// WO-07 树冠叶片：CC0 叶图集裁切 + 风摆 + 透光。
// 叶卡在树局部空间内是真实位置（Blender join 后顶点已烘进树空间），
// 所以按顶点高度加权摆动，树顶摆幅大、树干处为零。
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color, hint_default_white, filter_linear_mipmap, repeat_enable;
uniform vec3 tint : source_color = vec3(0.30, 0.37, 0.25);
uniform float wind_strength : hint_range(0.0, 0.12) = 0.035;
uniform float alpha_threshold : hint_range(0.0, 1.0) = 0.42;

void vertex() {
    float h = clamp(VERTEX.y / 6.0, 0.0, 1.0);
    float phase = TIME * 1.55 + VERTEX.x * 0.35 + VERTEX.z * 0.27;
    VERTEX.x += sin(phase) * wind_strength * h;
    VERTEX.z += cos(phase * 0.83) * wind_strength * 0.72 * h;
}

void fragment() {
    vec4 tex = texture(albedo_tex, UV);
    // 2026-12-19 外观审查「树冠发黑」：CC0 叶图集是单色剪影（Leaves_NormalTree_C 线性≈
    // 0.10/0.20/0.00、Leaf_Pine_C≈0.03/0.10/0.00，B 通道为 0），再乘 tint 等于二次压暗
    // （平面树 ≈0.015/0.042/0，读成黑绿块）。叶面形状由 alpha 给，基色直接用 tint（已经是叶子绿）。
    ALBEDO = tint;
    ALPHA = tex.a;
    ALPHA_SCISSOR_THRESHOLD = alpha_threshold;
    // 叶卡双面：背面法线翻转，避免整棵树在背光面读成黑块。
    NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
    ROUGHNESS = 0.82;
    SPECULAR = 0.20;
    BACKLIGHT = tint * 0.22;
}
