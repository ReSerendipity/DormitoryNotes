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

    // 薄云：投影到天顶平面，4 octave fbm；只在地平线以上出现。
    // P9-A1 调参：原 0.50–0.72 阈值高于 fbm 均值（≈0.47），白天几乎看不到云；
    // 收到 0.46–0.62 后平均云量约 25%，靠 cloud_cover 控制上限。
    vec2 cuv = d.xz / (h + 0.18) * vec2(0.60, 0.90);
    vec2 wind = vec2(TIME * 0.006, TIME * 0.0022);
    float dens = sl_fbm(cuv * 2.2 + wind);
    float cov = smoothstep(0.46, 0.62, dens) * cloud_cover
        * smoothstep(0.01, 0.22, h);
    vec3 cloud_col = mix(horizon_color * 0.72, sun_color * 1.15,
        pow(max(dot(d, normalize(sun_dir)), 0.0), 3.0) * 0.55);
    cloud_col += sun_color * pow(max(dot(d, normalize(sun_dir)), 0.0), 8.0) * 0.30;
    col = mix(col, cloud_col, cov);

    // 地平线以下：地面/海雾，避免出现纯黑。
    if (d.y < 0.0) {
        vec3 low = mix(horizon_color * 0.50, vec3(0.03, 0.035, 0.04), 0.60);
        col = mix(col, low, smoothstep(0.0, 0.35, -d.y));
    }

    COLOR = max(col, vec3(0.0));
}
