// P9-B3 金属/漆面磨损（零资产、共享 shader）
// 用于路灯杆/灯臂（IronPaint 程序化贴图）与长椅铁架（纯色底）。
// 世界空间噪声驱动底部锈渍与竖向雨痕；不采样法线、不新增贴图资产。
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color, hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D wear_noise : hint_default_black, filter_linear_mipmap, repeat_enable;
uniform vec4 base_color : source_color = vec4(1.0);
uniform float detail_scale = 3.0;    // V 向重复（灯杆旧 Uv1Scale=1,3）
uniform float wear_strength : hint_range(0.0, 1.0) = 0.42;
uniform vec3 rust_color : source_color = vec3(0.32, 0.20, 0.13);
uniform float rust_height = 0.75;
uniform float roughness_base : hint_range(0.0, 1.0) = 0.6;
uniform float metallic_base : hint_range(0.0, 1.0) = 0.2;

varying vec3 world_pos;

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec3 tex = texture(albedo_tex, vec2(UV.x, UV.y * detail_scale)).rgb;
    vec3 albedo = tex * base_color.rgb;

    // 噪声：R 打碎锈渍边界，G 形成竖向雨痕。
    vec2 nuv = vec2((world_pos.x + world_pos.z) * 0.85, world_pos.y * 0.35);
    vec3 n = texture(wear_noise, nuv).rgb;
    float bottom = 1.0 - smoothstep(0.0, rust_height,
        world_pos.y + (n.r - 0.5) * 0.45);
    float streak = smoothstep(0.55, 0.82, n.g) * smoothstep(0.2, 3.8, world_pos.y);
    float wear = clamp((bottom * 0.55 + streak * 0.35) * wear_strength * 2.0,
        0.0, 0.7);

    ALBEDO = mix(albedo, rust_color, wear);
    METALLIC = metallic_base * (1.0 - wear * 0.7);
    ROUGHNESS = mix(roughness_base, 0.88, wear);
    SPECULAR = 0.4;
}
