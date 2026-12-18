// P9-E 追加：白色底花草贴图的裁切卡片（零资产 shader）
// Grass.png 没有 alpha 通道，白底是图集背景；本 shader 丢弃近白像素，
// 并按 uv_scale 取左/局部条带。只用于 MultiMesh 卡片，不写回贴图。
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_disable;
uniform vec2 uv_offset = vec2(0.0);
uniform vec2 uv_scale = vec2(1.0);
uniform float key_threshold : hint_range(0.5, 1.0) = 0.90;
// 花图集的橙底：mipmap 会把透明背景的 RGB 混进来，单靠 α 裁切会露出色块；
// 这里再按颜色键丢一次（source_color 由 Godot 转到线性空间）。
uniform vec3 key_color : source_color = vec3(1.0, 0.376, 0.145);
uniform float key_tolerance = 0.0;
uniform float alpha_cutoff : hint_range(0.0, 1.0) = 0.3;

void fragment() {
    vec2 uv = uv_offset + UV * uv_scale;
    vec4 tex = texture(albedo_tex, uv);
    float min_channel = min(min(tex.r, tex.g), tex.b);

    // Grass.png 没有 Alpha，靠白底亮度键；Flowers.png 有 Alpha，低阈值裁切可保留
    // ETC2/mipmap 缩小后的花瓣轮廓。橙底色键只清理边缘半透明混色，避免误伤暖色花瓣。
    bool white_keyed = min_channel > key_threshold;
    bool alpha_keyed = tex.a < alpha_cutoff;
    bool edge_color_keyed = key_tolerance > 0.0
            && tex.a < 0.98
            && distance(tex.rgb, key_color) < key_tolerance;
    if (white_keyed || alpha_keyed || edge_color_keyed) {
        discard;
    }

    ALBEDO = tex.rgb;
    ALPHA = tex.a;
    ALPHA_SCISSOR_THRESHOLD = alpha_cutoff;
    // 交叉卡片随机朝向，背面法线必须翻转并补少量透光；否则门柱阴影里的花会读成黑红块。
    NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
    BACKLIGHT = tex.rgb * 0.16;
    ROUGHNESS = 0.92;
    SPECULAR = 0.1;
}
