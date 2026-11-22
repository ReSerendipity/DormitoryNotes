// P22 锈铁：程序化锈斑 + 金属度，零贴图
shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;

uniform vec3 base_color : source_color = vec3(0.10, 0.10, 0.11);
uniform vec3 rust_color : source_color = vec3(0.30, 0.15, 0.07);
uniform float metallic_amount : hint_range(0.0, 1.0) = 0.72;

varying vec3 v_wpos;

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
		p *= 2.05;
		a *= 0.5;
	}
	return s;
}

void vertex() {
	v_wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float rust = smoothstep(0.52, 0.78, fbm(v_wpos * 1.9));
	float fine = fbm(v_wpos * 40.0);
	ALBEDO = mix(base_color, rust_color * (0.85 + 0.3 * fine), rust);
	METALLIC = metallic_amount * (1.0 - rust * 0.85);
	ROUGHNESS = clamp(0.36 + rust * 0.45 + fine * 0.08, 0.2, 0.95);
	SPECULAR = 0.5;
}
