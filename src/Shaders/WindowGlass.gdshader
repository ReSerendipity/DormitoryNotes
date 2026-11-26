// 窗户玻璃：天光渐变 + 轻微高光，替代原先的纯色深蓝平板
// 目的：111 樘窗在正面平光下不再读成「贴纸」——上沿接天光偏亮、下沿落暗，
// 每樘窗自带一条竖向明暗，同时保留黄昏亮窗（DuskLitWindows 独立批次）叠在上面。
// 用 BoxMesh 的面 UV（每个面 0..1），所以不需要按世界高度换算，五层窗一致。
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;

uniform vec3 sky_color : source_color = vec3(0.30, 0.36, 0.47);
uniform vec3 deep_color : source_color = vec3(0.042, 0.050, 0.068);
uniform float gradient_power : hint_range(1.0, 3.0) = 2.1;
uniform float sheen_strength : hint_range(0.0, 0.4) = 0.14;
uniform float base_roughness : hint_range(0.0, 1.0) = 0.30;

void fragment() {
    // Godot BoxMesh 的面 UV：UV.y = 0 在「上」、1 在「下」（源仓 uvs 顺序 (0,0)(0,1)(1,1)(1,0)），
    // 所以这里先翻一次，t=1 才是窗顶。
    float t = 1.0 - clamp(UV.y, 0.0, 1.0);
    vec3 glass = mix(deep_color, sky_color, pow(t, gradient_power));
    // 顶部一条更亮的反光，模拟玻璃把天空翻进来
    glass += sheen_strength * vec3(0.55, 0.62, 0.72) * smoothstep(0.55, 0.95, t);
    ALBEDO = glass;
    ROUGHNESS = mix(base_roughness + 0.55, base_roughness, t);
    SPECULAR = 0.45;
    METALLIC = 0.10;
    EMISSION = glass * 0.12;
}
