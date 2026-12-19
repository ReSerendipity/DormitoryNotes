// P9-B2 草地世界空间材质（零资产）
// 目标：打破 120×170m 草坪的单色平铺——大尺度冷暖斑块 + 主路两侧踩踏/泥土磨损带。
// 采样程序化 T_Grass（AUD-401 同一张 512² 运行期贴图），UV 由世界坐标驱动，
// 避免盒子 UV 在 48×68 平铺下的规则重复；大尺度变化用 1 次运行时噪声图采样，
// 不在 1080p 逐像素跑 ALU 噪声（实测 ALU 版会掉约 12 fps）。
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color, hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D macro_noise : hint_default_black, filter_linear_mipmap, repeat_enable;
uniform float detail_scale = 0.35;   // 1/m：约 2.9m 一个贴图周期
uniform float macro_scale = 0.022;   // 1/m：约 45m 的大尺度斑块
uniform vec3 tint_dark : source_color = vec3(0.80, 0.90, 0.74);
uniform vec3 tint_dry : source_color = vec3(1.12, 1.06, 0.84);
uniform vec3 dirt_color : source_color = vec3(0.46, 0.38, 0.24);
uniform float dirt_strength : hint_range(0.0, 1.0) = 0.70;
uniform float road_center_x = 0.0;
uniform float road_half_width = 3.0;
uniform float road_wear_width = 4.5;
uniform float road_z_min = -87.0;
uniform float road_z_max = 2.0;
// 2026-12-19 外观审查「草地过饱和」：着色后整体向亮度灰混一点（0.20），
// 把实测 HSV 饱和度 0.48–0.49 压回 ~0.39，明度不变（混的是同亮度灰）。
uniform float desat : hint_range(0.0, 0.6) = 0.20;

varying vec3 world_pos;

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 wp = world_pos.xz;
    vec3 detail = texture(albedo_tex, wp * detail_scale).rgb;
    // 大尺度噪声图（R 低频 / B 中频）驱动干草斑块；一次采样替代 ALU 噪声。
    vec3 macro = texture(macro_noise, wp * macro_scale + vec2(0.31, 0.67)).rgb;
    float dry = smoothstep(0.38, 0.72, macro.r * 0.7 + macro.b * 0.3) * 0.85;
    vec3 albedo = detail * mix(tint_dark, tint_dry, dry);
    float grass_luma = dot(albedo, vec3(0.2126, 0.7152, 0.0722));
    albedo = mix(albedo, vec3(grass_luma), desat);

    // 主路两侧踩踏带：边界用噪声图中频打碎，避免一条直线。
    float edge = 1.0 - smoothstep(road_half_width, road_half_width + road_wear_width,
        abs(wp.x - road_center_x));
    float in_z = smoothstep(road_z_min - 6.0, road_z_min, wp.y)
        * (1.0 - smoothstep(road_z_max, road_z_max + 6.0, wp.y));
    float broken = clamp(0.35 + macro.g * 0.9, 0.35, 0.95);
    float wear = clamp(edge * in_z * broken * dirt_strength, 0.0, 1.0);
    albedo = mix(albedo, albedo * 0.42 + dirt_color * 0.38, wear * 0.9);

    ALBEDO = albedo;
    ROUGHNESS = mix(0.96, 1.0, wear);
    SPECULAR = 0.18;
}
