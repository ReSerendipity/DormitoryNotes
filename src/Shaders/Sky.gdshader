// P9-A1 程序化天空（零资产）
// 目标：替代 BGMode.Color 平涂；提供天顶/地平线渐变、太阳盘、月亮、星点、薄云。
// 参数由 DayNightLighting.ApplySkybox 按分钟写回；默认值保证无脚本时也可渲染。
shader_type sky;

uniform vec3 zenith_color : source_color = vec3(0.12, 0.16, 0.30);
uniform vec3 horizon_color : source_color = vec3(0.55, 0.66, 0.80);
uniform vec3 horizon_away_color : source_color = vec3(0.18, 0.22, 0.30);
uniform vec3 sun_dir = vec3(0.0, 0.35, 0.94);
uniform vec3 sun_color : source_color = vec3(1.0, 0.85, 0.65);
uniform float sun_energy = 0.8;
uniform vec3 moon_dir = vec3(-0.45, 0.60, 0.70);
uniform vec3 moon_color : source_color = vec3(0.72, 0.80, 1.0);
uniform float moon_energy = 0.0;
uniform float night_factor = 0.0;
uniform float cloud_cover = 0.25;
uniform float storm_mix = 0.0;
uniform float meteor_strength = 0.0;

float sl_hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float sl_noise2(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = sl_hash21(i);
    float b = sl_hash21(i + vec2(1.0, 0.0));
    float c = sl_hash21(i + vec2(0.0, 1.0));
    float d = sl_hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

float sl_fbm(vec2 p) {
    float sum = 0.0;
    float amp = 0.5;
    for (int i = 0; i < 3; i++) {
        sum += amp * sl_noise2(p);
        p = p * 2.03 + vec2(17.1, 9.2);
        amp *= 0.5;
    }
    return sum;
}

float sl_meteor(vec3 d, vec3 a, vec3 b, float width, out float t) {
    vec3 n = normalize(cross(a, b));
    vec3 mid = normalize(a + b);
    float plane = abs(dot(d, n));
    float band = smoothstep(width, 0.0, plane);
    float total = acos(clamp(dot(a, b), -1.0, 1.0));
    float ang = acos(clamp(dot(d, a), -1.0, 1.0));
    float arc = step(ang, total) * step(0.0, dot(d, mid));
    t = clamp(ang / max(total, 1e-4), 0.0, 1.0);
    return band * arc;
}

void sky() {
    vec3 d = normalize(EYEDIR);
    float h = max(d.y, 0.0);

    // 地平线朝太阳方向更暖，背向更冷。
    vec2 dxz = normalize(d.xz + vec2(1e-5));
    vec2 sxz = normalize(sun_dir.xz + vec2(1e-5));
    float toward_sun = clamp(dot(dxz, sxz) * 0.5 + 0.5, 0.0, 1.0);
    vec3 hcol = mix(horizon_away_color, horizon_color, toward_sun);
    vec3 col = mix(hcol, zenith_color, pow(h, 0.55));

    // 太阳：光晕 + 盘；太阳在地平线下时不显示。
    float mu = max(dot(d, normalize(sun_dir)), 0.0);
    float above = smoothstep(-0.02, 0.04, sun_dir.y);
    col += sun_color * sun_energy * above
        * (pow(mu, 8.0) * 0.10 + pow(mu, 64.0) * 0.40 + pow(mu, 600.0) * 2.0);
    float sun_disk = smoothstep(0.99985, 0.99995, mu);
    col += sun_color * sun_disk * 6.0 * sun_energy * above;

    // 月亮：低强度光晕 + 小盘。
    float mm = max(dot(d, normalize(moon_dir)), 0.0);
    col += moon_color * moon_energy * (pow(mm, 64.0) * 0.22 + pow(mm, 600.0) * 1.4);
    float moon_disk = smoothstep(0.9997, 0.9999, mm);
    col += moon_color * moon_disk * 3.0 * moon_energy;

    // 星点：按方向分格哈希 + 格内距离做小圆点；夜间可见，靠近地平线淡出。
    vec2 star_uv = vec2(atan(d.z, d.x) * 120.0,
        asin(clamp(d.y, -1.0, 1.0)) * 240.0);
    vec2 star_cell = floor(star_uv);
    vec2 star_f = fract(star_uv) - 0.5;
    float star_rnd = sl_hash21(star_cell);
    float star = smoothstep(0.10, 0.0, length(star_f)) * step(0.9965, star_rnd);
    col += vec3(0.85, 0.90, 1.0) * star * night_factor
        * smoothstep(0.0, 0.15, h) * 2.0;

    // 厚云层（M4）：两层 fbm 叠加，团块 + 侵蚀细节；暗底 + 向阳侧银边，
    // 目标是对齐参考图的“压城暗云”而不是 P9 的薄纱。
    vec2 cuv = d.xz / (h + 0.18) * vec2(0.60, 0.90);
    vec2 wind = vec2(TIME * 0.006, TIME * 0.0022);
    float base = sl_fbm(cuv * 1.20 + wind);
    float detail = sl_fbm(cuv * 3.70 - wind * 0.55 + vec2(3.7, 8.1));
    float shape = base * 0.78 + detail * 0.22;
    float cov = smoothstep(0.36, 0.52, shape) * cloud_cover
        * smoothstep(0.010, 0.14, h);

    // 云底：背光偏冷蓝灰；受光面：暖橙 + 银边（靠太阳方向权重）。
    float sun_prox = pow(max(dot(d, normalize(sun_dir)), 0.0), 3.0);
    vec3 cloud_dark = mix(horizon_away_color * 0.20, vec3(0.022, 0.028, 0.045), 0.68);
    vec3 cloud_lit = mix(horizon_color * 0.48, sun_color * 0.70, 0.45);
    vec3 cloud_col = mix(cloud_dark, cloud_lit, clamp(sun_prox * 0.70 + 0.08, 0.0, 1.0));

    // 银边：密度刚过阈值的一圈提亮，模拟云隙透光。
    float rim = smoothstep(0.36, 0.44, shape) - smoothstep(0.44, 0.58, shape);
    cloud_col += sun_color * rim * sun_prox * 1.05;

    col = mix(col, cloud_col, cov);

    // 黄昏压城：整片天空往石板蓝灰里压，地平线保留暖橙（参考图的冷暖对比）。
    vec3 storm = mix(vec3(0.050, 0.065, 0.095), horizon_color * 0.42,
        pow(max(0.0, 1.0 - h), 2.2));
    col = mix(col, storm, storm_mix * smoothstep(0.0, 0.22, h));

    // 流星尾迹（M4）：参考图的视觉锚点。暖色弹头 + 宽烟带，随黄昏强度出现。
    if (meteor_strength > 0.001) {
        vec3 ma = normalize(vec3(-0.42, 0.52, -0.74));
        vec3 mb = normalize(vec3(0.46, 0.16, -0.88));
        float t = 0.0;
        float core = sl_meteor(d, ma, mb, 0.006, t);
        float smoke = sl_meteor(d, ma, mb, 0.060, t);
        float head = pow(1.0 - t, 6.0);
        col += sun_color * core * meteor_strength * (0.18 + head * 1.5);
        col = mix(col, mix(cloud_dark * 0.65, vec3(0.018, 0.020, 0.028), 0.55),
                  smoke * meteor_strength * 0.30);
        col += sun_color * smoke * meteor_strength * head * 0.22;
    }

    // 地平线以下：地面/海雾，避免出现纯黑。
    if (d.y < 0.0) {
        vec3 low = mix(horizon_color * 0.50, vec3(0.03, 0.035, 0.04), 0.60);
        col = mix(col, low, smoothstep(0.0, 0.35, -d.y));
    }

    COLOR = max(col, vec3(0.0));
}
