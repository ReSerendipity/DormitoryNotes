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
    float total = acos(clamp(dot(a, b), -1.0, 1.0));
    float ang = acos(clamp(dot(d, a), -1.0, 1.0));
    // 两端都要收口：直接 step 会在尾迹尽头切出一条贯穿天空的直边。
    float arc = (1.0 - smoothstep(total * 0.78, total, ang))
        * smoothstep(0.0, 0.12, dot(d, mid));
    t = clamp(ang / max(total, 1e-4), 0.0, 1.0);
    // 宽度随 t 起伏，并把平面距离用噪声推歪：尾迹边缘才不会是一条笔直的切线。
    float w = width * (0.72 + 0.55 * sl_noise2(vec2(t * 4.3, 7.1)));
    float wobble = (sl_noise2(vec2(t * 13.0, 2.3)) - 0.5) * w * 0.65;
    float band = smoothstep(w, 0.0, plane + wobble);
    // 只允许从 a 向 b 的半边：ang 从 a 往反方向走也会变小，不裁掉的话烟柱
    // 会越过弹头继续扎到地平线以下。
    // 不再用半空间裁尾迹：天空球在地平线以下会被地面几何自然遮住，
    // 强行裁切反而把整条烟抹掉。保留完整弧线，让烟从左上斜贯到钟楼后。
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
        * (pow(mu, 8.0) * 0.12 + pow(mu, 64.0) * 0.55 + pow(mu, 600.0) * 0.38);
    float sun_disk = smoothstep(0.99985, 0.99995, mu);
    col += sun_color * sun_disk * 0.05 * sun_energy * above;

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
    // 域扭曲：低频噪声先推歪采样坐标，云团边缘才会卷曲，而不是圆滚滚的棉絮。
    vec2 warp = vec2(
        sl_fbm(cuv * 1.45 + vec2(2.3, 7.1)),
        sl_fbm(cuv * 1.45 + vec2(9.2, 4.7))) - 0.5;
    float base = sl_fbm(cuv * 1.20 + warp * 0.70 + wind);
    float detail = sl_fbm(cuv * 3.70 - wind * 0.55 + vec2(3.7, 8.1));
    float detail2 = sl_fbm(cuv * 9.10 + wind * 1.4 + vec2(11.3, 5.7));
    float shape = base * 0.55 + detail * 0.28 + detail2 * 0.17;
    float cov = smoothstep(0.20, 0.40, shape) * cloud_cover
        * smoothstep(0.010, 0.14, h);

    // 云底：背光偏冷蓝灰；受光面：暖橙 + 银边（靠太阳方向权重）。
    float sun_prox = pow(max(dot(d, normalize(sun_dir)), 0.0), 3.0);
    vec3 cloud_dark = mix(horizon_away_color * 0.06, vec3(0.006, 0.007, 0.012), 0.90);
    vec3 cloud_lit = mix(horizon_color * 0.30, sun_color * 0.55, 0.40);
    vec3 cloud_col = mix(cloud_dark, cloud_lit, clamp(sun_prox * 0.74 + 0.04, 0.0, 1.0));

    // 银边：密度刚过阈值的一圈提亮，模拟云隙透光。
    float rim = max(0.0, smoothstep(0.27, 0.37, shape) - smoothstep(0.39, 0.52, shape));
    cloud_col += sun_color * rim * sun_prox * 1.20;

    col = mix(col, cloud_col, cov);
    // 云体整体压暗：参考图是压城暗云，云心比云隙暗；银边在上面单独保留。
    col *= 1.0 - 0.88 * cov * smoothstep(0.02, 0.32, h);
    col += sun_color * rim * sun_prox * 0.50;

    // 黄昏压城：整片天空往石板蓝灰里压，地平线保留暖橙（参考图的冷暖对比）。
    vec3 storm = mix(vec3(0.022, 0.028, 0.048), horizon_color * 0.28,
        pow(max(0.0, 1.0 - h), 4.0));
    col = mix(col, storm, storm_mix * smoothstep(0.0, 0.30, h));

    // 流星尾迹（M4）：参考图的视觉锚点。暖色弹头 + 宽烟带，随黄昏强度出现。
    if (meteor_strength > 0.001) {
        // 弹头必须落在太阳/钟楼位置，尾迹向左上抬升到画面外；否则整条烟柱会
        // 斜插到地面，和参考图的“太阳在楼后、烟从楼后升起”完全错位。
        vec3 ma = normalize(vec3(-0.16, 0.20, -0.97));
        vec3 mb = normalize(vec3(-0.60, 0.76, -0.25));
        float t = 0.0;
        // 核心只留一条很细的灼热线；尾迹主体是暗烟，避免整条变成白色光带。
        float core = sl_meteor(d, ma, mb, 0.002, t);
        float smokeN = sl_meteor(d, ma, mb, 0.050, t);
        float smokeW = sl_meteor(d, ma, mb, 0.115, t);
        float smoke = max(smokeN, smokeW * 0.88);
        float head = pow(1.0 - t, 6.0);
        float hot = pow(1.0 - t, 24.0);
        float turb = 0.22 + 0.78 * sl_noise2(vec2(t * 23.0, 3.1));
        vec3 ember = vec3(1.0, 0.32, 0.08);
        // 烟带内部用 fbm 打碎，避免一条均匀的灰带；越靠近弹头越暖、越密。
        vec3 smokeCol = mix(vec3(0.30, 0.15, 0.11), vec3(0.62, 0.30, 0.18),
            0.16 + head * 0.24);
        col = mix(col, smokeCol,
            clamp(smoke * meteor_strength * 1.50 * (0.58 + 0.42 * turb), 0.0, 1.0));
        // 弹头是一颗亮橙火球，落在钟楼后方；只靠 core 细线会看不出“流星”。
        float headAng = acos(clamp(dot(d, ma), -1.0, 1.0));
        float headBall = smoothstep(0.055, 0.0, headAng);
        col += ember * headBall * meteor_strength * 5.0;
        col += ember * core * meteor_strength * (0.012 + head * 0.060);
        col += ember * smoke * meteor_strength * (0.010 + head * 0.080);
        col += ember * hot * meteor_strength * 1.7;
    }

    // 地平线以下：地面/海雾，避免出现纯黑。
    if (d.y < 0.0) {
        vec3 low = mix(horizon_color * 0.50, vec3(0.03, 0.035, 0.04), 0.60);
        col = mix(col, low, smoothstep(0.0, 0.35, -d.y));
    }

    COLOR = max(col, vec3(0.0));
}
