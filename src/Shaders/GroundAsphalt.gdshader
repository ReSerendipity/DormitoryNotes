// P9-B2 沥青主路世界空间材质（零资产）
// 目标：在 CC0 Asphalt009 上补三件事——大尺度深浅补丁、路缘磨白、轮迹带抛光；
// 贴图仍由世界坐标采样（约 3m 一周期），与旧材质 Uv1Scale 的铺装尺度一致。
// 不改路宽/走向/碰撞；修补块与井盖仍由 Vis_RoadWeathering 叠在上面。
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color, hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D macro_noise : hint_default_black, filter_linear_mipmap, repeat_enable;
uniform float detail_scale = 0.334;  // 1/m：约 3m 一个贴图周期（与 B1 前 Uv1Scale 一致）
uniform float macro_scale = 0.035;   // 1/m：约 28m 的深浅补丁
uniform vec3 edge_color : source_color = vec3(0.72, 0.71, 0.67);
uniform float half_width = 3.0;
uniform float edge_width = 0.85;
uniform float tire_offset = 1.05;
uniform float tire_width = 0.62;
uniform float edge_strength : hint_range(0.0, 1.0) = 0.55;

varying vec3 world_pos;

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 wp = world_pos.xz;
    vec3 detail = texture(albedo_tex, wp * detail_scale).rgb;
    // 大尺度噪声图（R 低频 / G 中频）驱动深浅补丁与路缘磨白。
    vec3 macro = texture(macro_noise, wp * macro_scale + vec2(0.23, 0.71)).rgb;
    float patch = smoothstep(0.32, 0.68, macro.r * 0.6 + macro.g * 0.4);
    vec3 albedo = detail * (0.86 + patch * 0.26);

    // 路缘磨白：靠边 1.0m 内渐强，噪声来自中频层；最外 16cm 再提亮成磨穿骨料带。
    float edge = smoothstep(half_width - edge_width, half_width - 0.02, abs(wp.x));
    float edge_noise = 0.55 + macro.g * 0.45;
    albedo = mix(albedo, mix(albedo, edge_color, 0.55),
        edge * edge_strength * edge_noise);

    float strip = smoothstep(half_width - 0.16, half_width - 0.015, abs(wp.x));
    albedo = mix(albedo, vec3(0.72, 0.70, 0.65), strip * 0.45);

    // 轮迹带：两条以路中心对称、约 0.62m 宽的微暗抛光带。
    float lane = 1.0 - smoothstep(tire_width * 0.5, tire_width,
        abs(abs(wp.x) - tire_offset));
    albedo *= 1.0 - lane * 0.12;

    ALBEDO = albedo;
    ROUGHNESS = 0.94 - lane * 0.10 + edge * 0.04;
    SPECULAR = 0.34;
}
