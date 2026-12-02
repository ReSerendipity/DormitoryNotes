// WO-03 全屏后期（零资产）：冷阴影/暖高光分级 + 暗角 + 颗粒 + 轻微色差。
// 只在 PC 高档挂载；HUD 在 CanvasLayer 1，本层在 0，不会把 UI 一起做后期。
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D screen_tex : hint_screen_texture, repeat_disable, filter_linear;
uniform float grade_strength : hint_range(0.0, 1.0) = 0.35;
uniform float vignette_strength : hint_range(0.0, 1.0) = 0.18;
uniform float grain_strength : hint_range(0.0, 0.12) = 0.022;
uniform float aberration_px : hint_range(0.0, 4.0) = 1.2;

float hash12(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

void fragment() {
    vec2 uv = SCREEN_UV;
    vec2 centered = uv - vec2(0.5);
    float r2 = dot(centered, centered);

    // 色差：中心为零，向边缘递增；按 1080p 像素换算，缩放分辨率时观感一致。
    vec2 ca = centered * (aberration_px / 1080.0) * (0.35 + r2 * 2.0);
    vec3 col;
    col.r = texture(screen_tex, uv + ca).r;
    col.g = texture(screen_tex, uv).g;
    col.b = texture(screen_tex, uv - ca).b;

    // 分级：暗部偏冷、亮部偏暖；再补一点饱和与 S 形对比。
    float luma = dot(col, vec3(0.2126, 0.7152, 0.0722));
    vec3 shadow_tint = vec3(-0.014, 0.001, 0.024);
    vec3 high_tint = vec3(0.030, 0.010, -0.016);
    col += mix(shadow_tint, high_tint, smoothstep(0.10, 0.85, luma)) * grade_strength;
    col = mix(vec3(luma), col, 1.06);
    col = (col - 0.5) * 1.05 + 0.5;

    // 暗角：四角压暗，中心保持。
    float vig = smoothstep(0.92, 0.28, length(centered));
    col *= mix(1.0, vig, vignette_strength);

    // 颗粒：逐帧变化，强度很低，只为去掉“塑料感”。
    float grain = hash12(uv * 1024.0 + vec2(TIME * 37.0, TIME * 53.0)) - 0.5;
    col += grain * grain_strength;

    COLOR = vec4(clamp(col, vec3(0.0), vec3(1.0)), 1.0);
}
