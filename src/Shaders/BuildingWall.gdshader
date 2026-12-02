// P9-B1 建筑外墙程序化材质（零资产、世界空间）
// 目标：打破三大楼体的纯色平涂——加细颗粒、底部潮渍、竖向雨痕、檐口下轻微脏边。
// 不采样贴图、不用 UV，避免 24m 墙上的重复感；只写 ALBEDO/ROUGHNESS。
shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;

uniform vec3 base_color : source_color = vec3(0.76, 0.72, 0.64);
uniform float grain_strength : hint_range(0.0, 0.25) = 0.07;
uniform float grime_strength : hint_range(0.0, 0.8) = 0.34;
uniform float grime_height : hint_range(0.0, 4.0) = 1.35;
uniform float streak_strength : hint_range(0.0, 0.6) = 0.16;
// WO-05：预制混凝土板分缝。0 = 关闭（食堂/宿舍维持原观感）。
uniform float panel_scale = 0.0;
uniform float panel_strength : hint_range(0.0, 0.6) = 0.0;

// P11-5：Blender 生成的灰泥细节图（世界空间采样，不吃 UV，不会在 24m 墙上拉伸）
// 注意：不加 source_color —— 这张图是“数据图”（均值 0.5 = 乘 1.0），
// 若按 sRGB 解码，0.5 会变成 0.21，整面墙会发暗发脏（首版实测）。
uniform sampler2D detail_tex : filter_linear_mipmap, repeat_enable;
uniform float detail_scale = 0.8;      // 每米 0.8 次 → 一张图铺约 1.25m，斑块更细
uniform float detail_strength : hint_range(0.0, 1.0) = 0.0;  // 0 = 关闭（贴图缺省时）

float wall_hash(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float wall_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = wall_hash(i);
    float b = wall_hash(i + vec2(1.0, 0.0));
    float c = wall_hash(i + vec2(0.0, 1.0));
    float d = wall_hash(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

varying vec3 world_pos;

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    // 楼体轴对齐：u 取 x+z（相邻两面连续），v 取高度。
    float u = world_pos.x + world_pos.z;
    float v = world_pos.y;

    // 细颗粒：两层单 octave 噪声叠加（不用 4 octave fbm，整面墙的逐像素成本
    // 在 1080p 下会吃掉 8–10 fps；两层足够打碎纯色平涂）。
    float grain = wall_noise(vec2(u, v) * 2.6) * 0.65
        + wall_noise(vec2(u, v) * 8.5) * 0.35;
    vec3 albedo = base_color * (1.0 - grain_strength + grain * grain_strength * 2.0);

    // P11-5 灰泥细节：贴图是均值 0.5 的灰图，这里只取它的相对起伏做乘法，
    // 不改整体明度（乘完均值仍为 1.0），避免把墙面整体压暗或提亮。
    if (detail_strength > 0.0) {
        vec3 detail = texture(detail_tex, vec2(u, v) * detail_scale).rgb;
        float delta = (detail.r - 0.5) * 2.0;
        albedo *= 1.0 + delta * detail_strength;
    }

    // 底部潮渍：0–1.35m 渐深，边缘用噪声打碎，避免一条直边。
    float bottom = 1.0 - smoothstep(0.0, grime_height,
        v + (wall_noise(vec2(u * 1.7, 3.1)) - 0.5) * 0.35);
    bottom = pow(clamp(bottom, 0.0, 1.0), 1.4);

    // 竖向雨痕：横向高频、纵向低频，从檐口往下淡出。
    float streak = wall_noise(vec2(u * 5.2, v * 0.22));
    streak = smoothstep(0.58, 0.86, streak) * smoothstep(0.10, 2.2, v);

    float dirt = clamp(bottom * grime_strength + streak * streak_strength,
        0.0, 0.75);
    albedo = mix(albedo, albedo * 0.58, dirt);

    // WO-05：3m 预制板分缝 + 每板轻微色差。只改墙面，不动窗/柱/线脚资产。
    if (panel_strength > 0.001 && panel_scale > 0.001) {
        vec2 g = vec2(u, v) / panel_scale;
        vec2 d = min(fract(g), 1.0 - fract(g)) * panel_scale;
        float joint = 1.0 - smoothstep(0.0, 0.022, min(d.x, d.y));
        vec2 pid = floor(g);
        float tone = wall_hash(pid * vec2(1.7, 2.3)) * 2.0 - 1.0;
        albedo *= 1.0 + tone * panel_strength * 0.10;
        albedo = mix(albedo, albedo * 0.66, joint * panel_strength * 1.8);
    }

    ALBEDO = albedo;
    ROUGHNESS = mix(0.94, 0.80, dirt);
    SPECULAR = 0.22;
}
