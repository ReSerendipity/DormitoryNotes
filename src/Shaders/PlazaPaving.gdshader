// WO-06 前庭石板铺装（零资产）：世界坐标分格 + 错缝 + 石面细节 + 湿斑。
// 与 BuildWetForecourt 的 2m/4m 几何缝共用同一坐标系；几何缝提供近景阴影，
// 本 shader 提供石板色差、细缝、磨损与湿反射。
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color, hint_default_white, filter_linear_mipmap, repeat_enable;
uniform float detail_scale = 0.42;   // 1/m：约 2.4m 一个贴图周期
uniform float tile_size = 2.0;       // m：主石板边长
uniform float wet_amount : hint_range(0.0, 1.0) = 0.45;
uniform vec3 base_tint : source_color = vec3(0.86, 0.84, 0.80);

varying vec3 world_pos;

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

float vnoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

float fbm2(vec2 p) {
    float s = 0.0;
    float a = 0.5;
    for (int i = 0; i < 4; i++) {
        s += a * vnoise(p);
        p = p * 2.03 + vec2(13.1, 7.7);
        a *= 0.5;
    }
    return s;
}

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 wp = world_pos.xz;
    vec2 tuv = wp / tile_size;
    vec2 tid = floor(tuv);
    vec2 tf = fract(tuv);
    float tile_rnd = hash21(tid);

    vec3 detail = texture(albedo_tex, wp * detail_scale).rgb;
    // 每块石板轻微色差：同一张石面贴图不再读成“一整块印刷布”。
    vec3 albedo = detail * (0.88 + 0.20 * tile_rnd);
    albedo *= 0.93 + 0.14 * fbm2(wp * 2.2 + vec2(3.1, 5.7));

    // 细缝：2m 主格 + 1m 错缝；几何缝仍在，shader 缝负责远看/近看的连续感。
    vec2 edge = min(tf, 1.0 - tf) * tile_size;
    float grout = smoothstep(0.010, 0.030, min(edge.x, edge.y));
    albedo = mix(vec3(0.16, 0.155, 0.145), albedo, grout);

    // 边缘磨白：行人踩踏集中在板边。
    float wear = 1.0 - smoothstep(0.0, 0.06, min(edge.x, edge.y));
    albedo = mix(albedo, albedo * 1.22, wear * 0.22);

    // 湿斑：低频斑块 + 更低频的水洼核心；只有湿区降粗糙度，靠 ReflectionProbe 出倒影。
    float wetMask = smoothstep(0.50, 0.70, fbm2(wp * 0.13 + vec2(3.1, 7.7)));
    wetMask *= smoothstep(0.36, 0.62, fbm2(wp * 0.055 + vec2(11.0, 2.0)));
    float wet = wetMask * wet_amount;
    albedo = mix(albedo, albedo * 0.58, wet);

    ALBEDO = albedo * base_tint;
    ROUGHNESS = mix(0.58, 0.10, wet) + 0.06 * fbm2(wp * 6.0);
    METALLIC = 0.0;
    SPECULAR = mix(0.34, 0.62, wet);
}
