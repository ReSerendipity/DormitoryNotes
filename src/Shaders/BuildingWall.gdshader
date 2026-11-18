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

float wall_fbm(vec2 p) {
    float sum = 0.0;
    float amp = 0.5;
    for (int i = 0; i < 4; i++) {
        sum += amp * wall_noise(p);
        p = p * 2.07 + vec2(11.3, 7.9);
        amp *= 0.5;
    }
    return sum;
}

varying vec3 world_pos;

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    // 楼体轴对齐：u 取 x+z（相邻两面连续），v 取高度。
    float u = world_pos.x + world_pos.z;
    float v = world_pos.y;

    // 细颗粒（近看不是塑料面）。
    float grain = wall_fbm(vec2(u, v) * 2.6);
    vec3 albedo = base_color * (1.0 - grain_strength + grain * grain_strength * 2.0);

    // 底部潮渍：0–1.35m 渐深，边缘用噪声打碎，避免一条直边。
    float bottom = 1.0 - smoothstep(0.0, grime_height,
        v + (wall_noise(vec2(u * 1.7, 3.1)) - 0.5) * 0.35);
    bottom = pow(clamp(bottom, 0.0, 1.0), 1.4);

    // 竖向雨痕：横向高频、纵向低频，从檐口往下淡出。
    float streak = wall_fbm(vec2(u * 5.2, v * 0.22));
    streak = smoothstep(0.52, 0.86, streak) * smoothstep(0.10, 2.2, v);

    float dirt = clamp(bottom * grime_strength + streak * streak_strength,
        0.0, 0.75);
    albedo = mix(albedo, albedo * 0.58, dirt);
    ALBEDO = albedo;
    ROUGHNESS = mix(0.94, 0.80, dirt);
    SPECULAR = 0.22;
}
