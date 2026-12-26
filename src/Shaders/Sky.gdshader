// P9-A1 程序化天空（零资产）
// 目标：替代 BGMode.Color 平涂；提供天顶/地平线渐变、太阳盘、月亮、星点、薄云。
// 参数由 DayNightLighting.ApplySkybox 按分钟写回；默认值保证无脚本时也可渲染。
shader_type sky;

uniform vec3 zenith_color : source_color = vec3(0.050, 0.048, 0.045);
uniform vec3 horizon_color : source_color = vec3(0.55, 0.66, 0.80);
uniform vec3 horizon_away_color : source_color = vec3(0.060, 0.058, 0.055);
uniform vec3 sun_dir = vec3(0.0, 0.35, 0.94);
uniform vec3 sun_color : source_color = vec3(1.0, 0.85, 0.65);
uniform float sun_energy = 0.8;
// 参考图的夕照破口不在可见太阳方位，而是压在钟楼正后方。glow_dir 是纯美术光位，
// 与 sun_dir 解耦：太阳仍按真实方位投影，云洞/破口按构图方向留。
uniform vec3 glow_dir = vec3(0.0, 0.12, -1.0);
uniform float glow_strength = 0.0;
uniform vec3 glow_color : source_color = vec3(1.0, 0.55, 0.30);
uniform vec3 moon_dir = vec3(-0.45, 0.60, 0.70);
uniform vec3 moon_color : source_color = vec3(0.72, 0.80, 1.0);
uniform float moon_energy = 0.0;
uniform float night_factor = 0.0;
uniform float cloud_cover = 0.25;
uniform float storm_mix = 0.0;
// 移动端天空片元方向在部分 GPU 上按低精度插值，噪声云会被撕成大块三角面；
// 该系数让移动端退到纯净渐变天（保留太阳/月亮/星点与夕照破口）。
uniform float cloud_amount = 1.0;
// 参考图最显眼的天空锚点：从左上斜贯到钟楼后的流星烟带。
// 桌面端默认开启，移动端在 VisualEnvironment 里写 0，保持纯净渐变天。
uniform float meteor_amount = 1.0;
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

// 流星烟带（桌面端）：在方向球上按“方位角/仰角”画一条从尾到头的
// 五段折线，宽度从尾部的宽烟收窄到弹头。只做暗烟芯 + 贴边余烬，
// 不再铺成横贯天空的粉色光带。
void sl_meteor_trail(vec3 d, inout vec3 col) {
    vec2 p = vec2(atan(d.x, -d.z), asin(clamp(d.y, -1.0, 1.0)));
    vec2 pts[6];
    pts[0] = vec2(-0.78, 0.68);
    pts[1] = vec2(-0.58, 0.54);
    pts[2] = vec2(-0.36, 0.42);
    pts[3] = vec2(-0.12, 0.33);
    pts[4] = vec2(0.02, 0.30);
    pts[5] = vec2(0.20, 0.34);

    float best = 1e9;
    float bt = 1.0;
    float bestA = 1e9;
    float btA = 0.0;
    float bestB = 1e9;
    float btB = 0.0;
    vec2 pA = p + vec2(0.016, 0.014);
    vec2 pB = p - vec2(0.014, 0.016);
    for (int i = 0; i < 5; i++) {
        vec2 a = pts[i];
        vec2 b = pts[i + 1];
        vec2 ab = b - a;
        float h = clamp(dot(p - a, ab) / max(dot(ab, ab), 1e-6), 0.0, 1.0);
        float dist = length(p - (a + ab * h));
        float t = (float(i) + h) / 5.0;
        if (dist < best) {
            best = dist;
            bt = t;
        }
        float hA = clamp(dot(pA - a, ab) / max(dot(ab, ab), 1e-6), 0.0, 1.0);
        float dA = length(pA - (a + ab * hA));
        if (dA < bestA) {
            bestA = dA;
            btA = (float(i) + hA) / 5.0;
        }
        float hB = clamp(dot(pB - a, ab) / max(dot(ab, ab), 1e-6), 0.0, 1.0);
        float dB = length(pB - (a + ab * hB));
        if (dB < bestB) {
            bestB = dB;
            btB = (float(i) + hB) / 5.0;
        }
    }

    // 尾部宽、头部窄；低频胀缩让烟团有鼓包，噪声只扰动边缘。
    // M7BX：参考图的烟柱是横贯天空的粗黑柱（尾部约占画面高度两成），原来 0.082 的
    // 尾宽在 75° FOV 下只有五十几像素，读成一条细线。这里加宽到 0.130、头部 0.020，
    // 再放大鼓包与摆动幅度，让边缘起伏撑得起这个宽度。
    float baseW = mix(0.158, 0.026, pow(bt, 0.72));
    float bulge = 0.86 + 0.30 * sl_noise2(vec2(bt * 13.0, 2.3));
    float w = baseW * bulge;
    float wobble = ((sl_noise2(vec2(bt * 34.0, 7.3)) - 0.5) * 1.35
        + sin(bt * 10.0 + 0.8) * 0.34 + sin(bt * 4.4 + 2.1) * 0.20) * w;
    best = max(0.0, best + wobble);
    // M7BX：烟带是 5 段折线求距离，加宽以后折点会显成「台阶」。除沿程摆动外再叠一层
    // 二维域扰动（p 空间），把多边形拐角打碎成烟团边缘。
    best = max(0.0, best + (sl_noise2(p * 42.0 + vec2(bt * 3.1, 4.1)) - 0.5) * w * 0.55);
    float band = smoothstep(w * 1.38, w * 0.30, best);
    float core = smoothstep(w * 0.66, 0.0, best);
    float turb = 0.82 + 0.18 * sl_noise2(vec2(bt * 24.0, 3.7));
    float puff = 0.92 + 0.08 * smoothstep(0.22, 0.78,
        sl_noise2(vec2(bt * 8.0, 6.4)));
    float smoke = band * (0.42 + 0.58 * core) * (0.75 + 0.25 * turb) * puff;

    float heat = smoothstep(0.35, 1.0, bt);
    vec3 smokeCol = mix(vec3(0.010, 0.008, 0.007), vec3(0.060, 0.026, 0.015),
        heat * 0.45);
    // 外圈灰褐烟晕：只在不这么黑的暗云上勾出烟的体积，不形成亮环。
    float halo = smoothstep(w * 2.6, w * 0.80, best);
    col = mix(col, vec3(0.075, 0.047, 0.036),
        halo * 0.14 * (1.0 - heat * 0.35) * meteor_amount * meteor_strength);
    col = mix(col, smokeCol, clamp(smoke * 1.12, 0.0, 0.985)
        * meteor_amount * meteor_strength);
    // 烟带贴边的余烬：窄、断续，只给烟团勾一点暖边。
    float rim = smoothstep(w * 0.70, w * 0.95, best)
        - smoothstep(w * 1.02, w * 1.35, best);
    float rimNoise = 0.35 + 0.65 * sl_noise2(vec2(bt * 42.0, 5.1));
    col += vec3(0.88, 0.30, 0.10) * rim * rimNoise
        * (0.04 + heat * 0.30) * (1.0 - smoothstep(0.82, 0.98, bt))
        * meteor_amount * meteor_strength;
    col += vec3(0.32, 0.19, 0.13) * rim * rimNoise
        * (0.05 + heat * 0.06) * meteor_amount * meteor_strength;

    // 两条更细的伴烟：只在中段出现，向弹头方向淡出；不勾亮边，
    // 否则在暗云上会读成三条平行橙线。
    float wA = mix(0.060, 0.010, pow(btA, 0.72));
    float sideA = smoothstep(wA * 1.45, wA * 0.30, bestA);
    float fadeA = smoothstep(0.06, 0.20, btA) * (1.0 - smoothstep(0.58, 0.88, btA));
    col = mix(col, vec3(0.036, 0.026, 0.021), sideA * 0.52 * fadeA
        * meteor_amount * meteor_strength);

    float wB = mix(0.066, 0.010, pow(btB, 0.72));
    float sideB = smoothstep(wB * 1.45, wB * 0.30, bestB);
    float fadeB = smoothstep(0.10, 0.26, btB) * (1.0 - smoothstep(0.60, 0.90, btB));
    col = mix(col, vec3(0.032, 0.023, 0.018), sideB * 0.44 * fadeB
        * meteor_amount * meteor_strength);

    float coreGlow = smoothstep(w * 0.55, 0.0, best);
    float lead = smoothstep(0.70, 1.0, bt) * coreGlow;
    col += vec3(1.0, 0.34, 0.08) * lead * 0.55
        * meteor_amount * meteor_strength;

    vec2 hdir = normalize(pts[5] - pts[4]);
    vec2 hperp = vec2(-hdir.y, hdir.x);
    vec2 hp = p - pts[5];
    float hd = length(vec2(dot(hp, hdir) * 0.55, dot(hp, hperp)));
    float headHalo = smoothstep(0.065, 0.0, hd);
    float head = smoothstep(0.024, 0.0, hd);
    float headCore = smoothstep(0.011, 0.0, hd);
    col += vec3(1.0, 0.28, 0.05) * headHalo * 0.35
        * meteor_amount * meteor_strength;
    col += vec3(1.0, 0.30, 0.055) * head * 2.20
        * meteor_amount * meteor_strength;
    col += vec3(1.0, 0.73, 0.38) * headCore * 3.00
        * meteor_amount * meteor_strength;
}

void sky() {
    vec3 d = normalize(EYEDIR);
    float h = max(d.y, 0.0);

    // 地平线暖色只朝构图破口方向扩散；背向仍是暗蓝灰，避免整圈地平线都变成粉色。
    vec2 dxz = normalize(d.xz + vec2(1e-5));
    vec2 gxz = normalize(glow_dir.xz + vec2(1e-5));
    float toward_glow = clamp(dot(dxz, gxz), 0.0, 1.0);
    float hcol_mix = pow(toward_glow, 20.0) * (1.0 - smoothstep(0.02, 0.30, h));
    vec3 hcol = mix(horizon_away_color, horizon_color, hcol_mix);
    vec3 col = mix(hcol, zenith_color, pow(h, 0.55));

    // 太阳：光晕 + 盘；太阳在地平线下时不显示。
    float mu = max(dot(d, normalize(sun_dir)), 0.0);
    float above = smoothstep(-0.02, 0.04, sun_dir.y);
    col += sun_color * sun_energy * above
        * (pow(mu, 8.0) * 0.12 + pow(mu, 64.0) * 0.55 + pow(mu, 600.0) * 0.38);
    float sun_disk = smoothstep(0.99985, 0.99995, mu);
    col += sun_color * sun_disk * 0.05 * sun_energy * above;
    // 参考图的夕阳不是一颗孤立亮点，而是贴着地平线、从楼后漫出来的一大片暖光。
    // 用低频天顶权重铺开，避免只有太阳附近一圈光晕。
    float low_glow = pow(max(0.0, 1.0 - h * 1.8), 2.5) * pow(toward_glow, 18.0);
    col += sun_color * low_glow * 0.30 * above;

    // 构图破口：低空一大片橙粉天光，中心压在楼后；云层在它周围让开。
    float mu_glow = max(dot(d, normalize(glow_dir)), 0.0);
    float glow_alt = pow(max(0.0, 1.0 - h * 1.10), 2.5);
    float glow_burst = pow(mu_glow, 18.0) * glow_alt * glow_strength * 2.0;
    float glow_core = pow(mu_glow, 56.0) * smoothstep(0.0, 0.14, h)
        * pow(max(0.0, 1.0 - h * 1.8), 2.0) * glow_strength;
    col += glow_color * (glow_burst * 0.55 + glow_core * 7.00);
    // 破口是低空地平线现象：必须随仰角衰减，否则 dot 在整条子午线上都接近 1，
    // 会把头顶的云也染成粉色（M7W 首轮过曝的原因）。
    // V4c C1：云洞边缘放宽（0.935→0.982 只有 0.047 宽，在暗云上切出硬边色带），
    // 扩到 0.900→0.995，让云量/压城/破口三者过渡连续；glow_strength=warm，白昼/夜里为 0。
    float glow_hole = smoothstep(0.900, 0.995, mu_glow) * glow_alt
        * glow_strength;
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

    // 参考图是全屏一整块压城暗云，云团尺度必须够大；原来的高频碎云会读成
    // 晴朗天的鱼鳞云。低频底 + 中频侵蚀 + 少量高频毛边。
    vec2 cuv = d.xz / (h + 0.18) * vec2(0.45, 0.72);
    vec2 wind = vec2(TIME * 0.006, TIME * 0.0022);
    vec2 warp = vec2(
        sl_fbm(cuv * 1.15 + vec2(2.3, 7.1)),
        sl_fbm(cuv * 1.15 + vec2(9.2, 4.7))) - 0.5;
    float base = sl_fbm(cuv * 1.9 + warp * 0.90 + wind);
    float detail = sl_fbm(cuv * 5.4 - wind * 0.55 + vec2(3.7, 8.1));
    float detail2 = sl_fbm(cuv * 12.0 + wind * 1.4 + vec2(11.3, 5.7));
    float shape = base * 0.62 + detail * 0.30 + detail2 * 0.08;
    float cov = smoothstep(0.16, 0.36, shape) * cloud_cover
        * smoothstep(0.010, 0.14, h) * cloud_amount;
    // 太阳位置 + 构图破口都要留出云洞：参考图的亮橙天光正是从钟楼后的云缝里透出来的。
    float sun_hole = smoothstep(0.72, 0.96, mu) * smoothstep(0.0, 0.25, h);
    cov *= mix(1.0, 0.15, sun_hole) * mix(1.0, 0.04, glow_hole);

    // 云底：背光偏冷蓝灰；受光面：暖橙 + 银边（靠太阳方向权重）。
    float sun_prox = pow(max(dot(d, normalize(sun_dir)), 0.0), 3.0);
    float glow_prox = pow(mu_glow, 40.0) * glow_alt * glow_strength;
    float glow_near = pow(mu_glow, 18.0) * glow_alt * glow_strength;
    vec3 cloud_dark = mix(horizon_away_color * 0.06, vec3(0.052, 0.048, 0.046), 0.86);
    vec3 cloud_lit = mix(horizon_color * 0.18, sun_color * 0.58, 0.48);
    float density = smoothstep(0.08, 0.34, shape);
    vec3 cloud_col = mix(cloud_lit, cloud_dark,
        clamp(density * 0.98 + (1.0 - sun_prox) * 0.10, 0.0, 1.0));
    // 破口核心一小圈云被夕照染成橙粉；范围必须窄，否则整片天空都会发粉。
    cloud_col += glow_color * glow_prox * 0.45;
    cloud_col += glow_color * pow(mu_glow, 64.0) * glow_alt * glow_strength * 0.15;
    // 破口外一圈：云缘吃到的暖反照，比核心宽但比整片天窄。
    cloud_col += glow_color * glow_near * 0.08;
    // 云体内部再吃一层低频明暗，避免整片云压成一个均匀色块。
    cloud_col *= 0.48 + 0.55 * base + 0.40 * detail;
    // 云体浮雕：用两个方向的一阶差分把低频云团从平涂灰幕里推出来，
    // 只改明暗不改覆盖率，避免再次变成一整片均匀灰。
    float bX = sl_fbm((cuv + vec2(0.040, 0.0)) * 1.9 + warp * 0.90 + wind);
    float bY = sl_fbm((cuv + vec2(0.0, 0.040)) * 1.9 + warp * 0.90 + wind);
    float relief = clamp((base - bX) * 1.15 + (base - bY) * 0.75, -0.65, 0.65);
    cloud_col *= 1.0 + relief * 0.72;

    // 银边：密度刚过阈值的一圈提亮，模拟云隙透光。破口边缘用暖橙而不是银白。
    float rim = max(0.0, smoothstep(0.20, 0.30, shape) - smoothstep(0.34, 0.46, shape))
        * cloud_amount;
    float light_prox = sun_prox + glow_near * 0.90;
    cloud_col += mix(sun_color, glow_color, glow_strength) * rim * light_prox * 1.00;
    cloud_col += vec3(0.52, 0.49, 0.44) * rim * 0.45;

    col = mix(col, cloud_col, cov);
    // 云体整体压暗：参考图是压城暗云，云心比云隙暗；银边在上面单独保留。
    col *= 1.0 - 0.52 * cov * smoothstep(0.02, 0.42, h);
    // 高天补一层大团暗云：低空云带已够密，但越肩机位抬头时仍会露出大片干净蓝灰；
    // 参考图的高天是压城云盖，这里用低频 base 作为云块，不做全覆盖。
    float highMass = smoothstep(0.12, 0.55, h)
        * smoothstep(0.30, 0.52, base) * cloud_cover * cloud_amount;
    col = mix(col, cloud_col * 0.62, highMass * (0.34 + 0.14 * relief));
    // 高天兜底压暗：越肩抬头时高频云块常常刚好落在低值区，会露出一整片蓝灰。
    // 用仰角权重叠一层低频暗云，保证上半屏始终是压城天色。
    float upperMass = smoothstep(0.08, 0.55, h) * cloud_cover * cloud_amount
        * (0.10 + 0.45 * base);
    col = mix(col, cloud_col * 0.50, clamp(upperMass, 0.0, 0.42));
    col += mix(sun_color, glow_color, glow_strength) * rim * light_prox * 0.45;

    // 黄昏压城：整片天空往石板蓝灰里压，地平线保留暖橙（参考图的冷暖对比）。
    // 破口附近不压，否则夕照会被石板灰洗掉。
    vec3 storm = mix(vec3(0.040, 0.036, 0.032), vec3(0.105, 0.052, 0.030),
        pow(max(0.0, 1.0 - h), 6.0));
    col = mix(col, storm, storm_mix * smoothstep(0.0, 0.55, h)
        * (1.0 - 0.74 * glow_hole));

    // 云洞核心填一块暖橙天光，避免 AgX 把高亮渐变洗成粉紫；
    // 范围仍随仰角收窄，只覆盖钟楼后那一块。
    // V4c C1：与 glow_hole 同步放宽，避免暖橙补丁与周围云体之间出现轮廓硬边。
    float glow_patch = smoothstep(0.915, 0.997, mu_glow)
        * (1.0 - smoothstep(0.05, 0.28, h)) * glow_strength;
    vec3 glow_hot = mix(glow_color, vec3(1.0, 0.55, 0.20), 0.45) * 1.35;
    col = mix(col, glow_hot, glow_patch * 0.85);

    if (meteor_amount > 0.001 && meteor_strength > 0.001) {
        sl_meteor_trail(d, col);
    }

    // 地平线以下：地面/海雾，避免出现纯黑。
    if (d.y < 0.0) {
        vec3 low = mix(horizon_color * 0.50, vec3(0.03, 0.035, 0.04), 0.60);
        col = mix(col, low, smoothstep(0.0, 0.35, -d.y));
    }

    COLOR = max(col, vec3(0.0));
}
