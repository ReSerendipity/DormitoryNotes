shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

instance uniform float pool_strength = 0.0;
// P16 湿反光：灯头点光相对面片中心的偏移（CampusSpike.Lamp 按 faceSign 写入；
// 默认值 = 灯头正上方 4.06m，未写入时退化为"灯在面片正上方"）。
instance uniform vec3 lamp_rel = vec3(0.0, 4.06, 0.0);
uniform vec4 pool_color : source_color = vec4(1.0, 0.88, 0.68, 1.0);

// P16 湿反光条：夜雨后的路面在灯下出现沿视线拉长的镜面反射亮条。
// 构造（全 VIEW 驱动，随相机移动）：把灯位对路面做平面镜像得"镜像灯"，
// 相机→镜像灯的视线与地面交出镜面反射点 P*；亮条 = 片元到
// [灯基 → P*] 地面线段的垂轴高斯 × 轴向包络。
// 这正是湿路面微观粗糙面把"灯的镜像"拖成一条拖尾的几何：条在灯基与反射点
// 之间、方向随相机走、离灯远/离轴远都迅速衰减，不会整片均匀提亮。
// 轴向包络在 t≈0.45 处鼓成峰值（"条"从光斑里读出来），灯基端留 wet_base 底值
// 与 P15 光斑核心融合、反射点端收敛——峰值避开核心也让过曝余量更大
// （增益直接叠在 a≈1 的核心上是 v4/v5 版 >200 像素超标的教训）。
// 调参旋钮（共享材质级）：wet_gain 峰值增益 / wet_width 垂轴宽度(1/σ²) /
// wet_base 灯基端包络底值 / wet_cap 总乘数上限。P15 基础光斑
// （尺寸/高度/强度/view_fade）不动。
uniform float wet_gain = 2.6;
uniform float wet_width = 11.0;
uniform float wet_base = 0.35;
// AgX 高光去饱和护栏：总乘数超过它，近距灯池（view_fade 半开）的可见缘会
// 越过 tonemap 拐点渲染成"无灯源白椭圆"（P15 否决过的 artifact；v6 版实测
// s3 机位 ×3.3 时复现、×2.8 以内安全），故对 (1+gain·streak) 设硬上限。
uniform float wet_cap = 2.8;

varying float view_fade;
varying vec3 v_world;
varying vec3 v_center;

// P15 复核：贴地加色面片一旦落到镜头脚下（gate 机位正下方那盏灯），
// 会变成路面上一块没有灯源的白色椭圆。按"面片中心到相机距离"淡出，
// 3m 内完全收掉、9m 外全强，远处灯池不受影响。
void vertex() {
    v_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    v_center = MODEL_MATRIX[3].xyz;
    float dist = distance(INV_VIEW_MATRIX[3].xyz, v_world);
    view_fade = smoothstep(3.0, 9.0, dist);
}

void fragment() {
    vec2 uv = UV - vec2(0.5);
    float d = length(uv) * 2.0;
    float a = smoothstep(1.0, 0.25, d);
    a *= a;

    // —— 湿反光条（镜像反射点构造，全在地面 XZ 上）——
    vec3 cam = INV_VIEW_MATRIX[3].xyz;          // 相机世界位
    vec2 base_h = v_center.xz;                  // 灯基/面片中心地面位
    float h_cam = max(cam.y, 0.2);              // 相机高（防 0）
    float h_lamp = max(v_center.y + lamp_rel.y, 0.5); // 灯头离地高（≈4.2）
    float D = distance(cam.xz, base_h);
    vec2 to_cam = (cam.xz - base_h) / max(D, 0.001);  // 灯基→相机（防 D=0 除零）
    // 镜面反射点：相机→镜像灯（对路面 y=0 镜像）连线与地面的交点，
    // 距灯基 (1−k)·D，k = h_cam/(h_cam+h_lamp)。
    float k = h_cam / (h_cam + h_lamp);
    vec2 star = base_h + to_cam * ((1.0 - k) * D);
    // 片元到 [灯基, P*] 线段的垂轴距离 → 高斯亮条；轴向包络中段鼓包。
    vec2 pa = v_world.xz - base_h;
    vec2 ba = star - base_h;
    float t = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-4), 0.0, 1.0);
    float d_perp = distance(v_world.xz, base_h + ba * t);
    float bell = exp(-pow((t - 0.45) / 0.30, 2.0));
    float streak = exp(-d_perp * d_perp * wet_width) * mix(wet_base, 1.0, bell);

    ALBEDO = pool_color.rgb;
    ALPHA = a * pool_strength * view_fade
            * min(1.0 + wet_gain * streak, wet_cap);
}
