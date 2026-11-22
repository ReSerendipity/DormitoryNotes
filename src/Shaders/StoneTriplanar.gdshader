// P22 石材三平面着色：世界坐标程序化噪声，不依赖贴图（零资产路线）
shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;

uniform vec3 base_color : source_color = vec3(0.58, 0.57, 0.55);
uniform float grain_scale = 22.0;
uniform float speckle_scale = 300.0;
uniform float dirt_height = 1.6;

varying vec3 v_wpos;
varying vec3 v_wnrm;

float hash13(vec3 p) {
	p = fract(p * 0.1031);
	p += dot(p, p.zyx + 31.32);
	return fract((p.x + p.y) * p.z);
}

float vnoise(vec3 x) {
	vec3 i = floor(x);
	vec3 f = fract(x);
	f = f * f * (3.0 - 2.0 * f);
	float a = mix(hash13(i + vec3(0.0, 0.0, 0.0)), hash13(i + vec3(1.0, 0.0, 0.0)), f.x);
	float b = mix(hash13(i + vec3(0.0, 1.0, 0.0)), hash13(i + vec3(1.0, 1.0, 0.0)), f.x);
	float c = mix(hash13(i + vec3(0.0, 0.0, 1.0)), hash13(i + vec3(1.0, 0.0, 1.0)), f.x);
	float d = mix(hash13(i + vec3(0.0, 1.0, 1.0)), hash13(i + vec3(1.0, 1.0, 1.0)), f.x);
	return mix(mix(a, b, f.y), mix(c, d, f.y), f.z);
}

float fbm(vec3 p) {
	float s = 0.0;
	float a = 0.5;
	for (int i = 0; i < 4; i++) {
		s += a * vnoise(p);
		p *= 2.03;
		a *= 0.5;
	}
	return s;
}

void vertex() {
	v_wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	v_wnrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

void fragment() {
	float m = fbm(v_wpos * 2.6);
	float grain = fbm(v_wpos * grain_scale);
	float sp = hash13(floor(v_wpos * speckle_scale));
	float tone = 0.88 + 0.20 * m + 0.10 * grain - 0.07 * step(0.70, sp);
	// 花岗岩暖偏：偏冷的天光下仍保住暖灰底（0.94 蓝分量压一档）
	ALBEDO = base_color * tone * vec3(1.04, 1.005, 0.935);
	ROUGHNESS = clamp(0.60 - 0.14 * m + 0.12 * sp, 0.22, 0.95);
	SPECULAR = 0.30;
	// 底部脏 + 竖向雨痕
	float rain = smoothstep(0.55, 0.95, fbm(vec3(v_wpos.x * 6.0, v_wpos.y * 0.6, v_wpos.z * 6.0)));
	ALBEDO *= 1.0 - 0.10 * rain;
	ALBEDO *= mix(0.80, 1.0, smoothstep(0.15, dirt_height, v_wpos.y));
}
