using Godot;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// ART-01：命名 NPC 的写实外观（复用主角 v4 HQ 骨架/动作，不再做二次蒙皮）。
    ///
    /// 为什么不用 crowd_v5 重绑：crowd_v5 是减面复制，权重迁移后躯干会炸成布条
    /// （2026-12-13 实测两版：最近面插值 + 骨骼热力自动权重都失败）。
    /// 直接用已验收的主角 v4 HQ（67 骨 / idle-walk-run 7 动作 / 1.70m）实例化，
    /// 按表面换材质：hero_head 走头部贴图 + 发色 uniform，其余走身体图集 + 制服染色。
    /// 六套外观 = 6 个制服乘色 + 4 档发色，脸/手保持同一张贴图不染色。
    /// </summary>
    public static class NpcRiggedVisual
    {
        private const string BodyTexturePath =
            "res://assets/art/models/avatar/ai_hero_v4_basecolor.jpg";
        private const string HeadTexturePath =
            "res://assets/art/models/avatar/ai_hero_v4_head_basecolor.png";

        /// <summary>P1-1：具名 NPC 近档（&lt; 10.5m）使用的全量 HQ 模型——就是主角本体资产
        /// （body 92k + head 15.6k 面，67 骨 / 7 动作），远档仍是 npc_lod_v1（StudentModel）。</summary>
        public const string NearModelPath =
            "res://assets/art/models/avatar/ai_hero_v4_hq.glb";

        /// <summary>六套校服乘色（白底图集上做低饱和染色，避免把脸/手带色）。</summary>
        private static readonly Color[] UniformTints =
        {
            new Color(0.50f, 0.62f, 0.92f), // 藏青
            new Color(1.00f, 0.94f, 0.78f), // 米白
            new Color(0.58f, 0.84f, 0.64f), // 墨绿
            new Color(0.95f, 0.75f, 0.50f), // 卡其
            new Color(0.90f, 0.52f, 0.58f), // 酒红
            new Color(0.66f, 0.70f, 0.80f), // 灰蓝
        };

        /// <summary>六档肤色乘色：只乘皮肤像素，脸不会跟制服一个色。</summary>
        private static readonly Vector3[] SkinTints =
        {
            new Vector3(1.02f, 0.98f, 0.94f),
            new Vector3(0.98f, 0.92f, 0.84f),
            new Vector3(1.00f, 0.95f, 0.88f),
            new Vector3(0.95f, 0.88f, 0.80f),
            new Vector3(1.04f, 1.00f, 0.96f),
            new Vector3(0.97f, 0.91f, 0.86f),
        };

        /// <summary>发色档：黑/深棕/栗/冷黑（只作用在低亮度像素）。</summary>
        private static readonly Color[] HairColors =
        {
            new Color(0.07f, 0.07f, 0.08f),
            new Color(0.16f, 0.11f, 0.08f),
            new Color(0.24f, 0.15f, 0.10f),
            new Color(0.09f, 0.10f, 0.13f),
        };

        private const string BodyShaderCode = @"
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color;
uniform vec3 tint : source_color = vec3(1.0);
// 2026-12-19：vertex() 里的 VERTEX 是蒙皮后的骨架单位（头顶=1.0 ≈ 1.70m），不是米。
// 旧阈值 0.72–1.40 只覆盖 1.22m 以上 → 成品只染了肩领一圈（胸腹仍白）。
// 新带：鞋(≤0.05)排除，长裤 0.05–0.50、外套 0.50–0.82（领口 0.82 内收边）。
uniform float cloth_low = 0.06;
uniform float cloth_high = 0.825;

varying vec3 model_pos;

void vertex() {
    model_pos = VERTEX;
}

void fragment() {
    vec3 c = texture(albedo_tex, UV).rgb;
    float m = smoothstep(cloth_low, cloth_low + 0.03, model_pos.y)
            * (1.0 - smoothstep(cloth_high - 0.025, cloth_high, model_pos.y));
    ALBEDO = mix(c, c * tint, m);
    ROUGHNESS = 0.66;
    METALLIC = 0.0;
    SPECULAR = 0.28;
}
";

        private const string HeadShaderCode = @"
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color;
uniform float hair_roughness = 0.66;
uniform float skin_roughness = 0.70;
uniform vec3 hair_color : source_color = vec3(0.08, 0.08, 0.10);
uniform vec3 skin_tint : source_color = vec3(1.0);

void fragment() {
    vec3 c = texture(albedo_tex, UV).rgb;
    float lum = dot(c, vec3(0.2126, 0.7152, 0.0722));
    float hair = 1.0 - smoothstep(0.045, 0.20, lum);
    vec3 skin = c * skin_tint;
    vec3 hair_base = mix(c, hair_color, 0.62);
    ALBEDO = mix(skin, hair_base, hair);
    ROUGHNESS = mix(skin_roughness, hair_roughness, hair);
    SPECULAR = mix(0.14, 0.18, hair);
    METALLIC = 0.0;
    RIM = 0.10 * hair;
    RIM_TINT = 0.42;
}
";

        public static void Apply(Node3D model, int variant)
        {
            Texture2D? bodyTex = GD.Load<Texture2D>(BodyTexturePath);
            Texture2D? headTex = GD.Load<Texture2D>(HeadTexturePath);

            Color tint = UniformTints[Mathf.Abs(variant) % UniformTints.Length];
            Color hair = HairColors[Mathf.Abs(variant / 2) % HairColors.Length];

            Material bodyMat;
            if (bodyTex != null)
            {
                var bodyShaderMat = new ShaderMaterial
                {
                    ResourceName = "NpcUniform",
                    Shader = new Shader { Code = BodyShaderCode },
                };
                bodyShaderMat.SetShaderParameter("albedo_tex", bodyTex);
                bodyShaderMat.SetShaderParameter("tint", tint);
                bodyMat = bodyShaderMat;
            }
            else
            {
                bodyMat = new StandardMaterial3D
                {
                    ResourceName = "NpcUniform",
                    AlbedoColor = tint,
                    Roughness = 0.66f,
                };
            }

            Material headMat = bodyMat;
            if (headTex != null)
            {
                var shaderMat = new ShaderMaterial
                {
                    ResourceName = "NpcHead",
                    Shader = new Shader { Code = HeadShaderCode },
                };
                shaderMat.SetShaderParameter("albedo_tex", headTex);
                shaderMat.SetShaderParameter("hair_color", hair);
                shaderMat.SetShaderParameter("skin_tint",
                    SkinTints[Mathf.Abs(variant) % SkinTints.Length]);
                headMat = shaderMat;
            }

            int headSurfaces = 0;
            foreach (Node node in model.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is not MeshInstance3D mesh || mesh.Mesh == null)
                    continue;

                mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
                // ART-01 性能：六名 NPC 各 6 万顶点级蒙皮，远处全量绘制会把 Medium
                // 从 49.7fps 拖到 41fps（2026-12-13 --p22-perf 实测）。28m 外整体隐藏，
                // 走近再出（淡入 2m），与人群 LOD 的 26m 阈值同量级。
                mesh.VisibilityRangeEnd = 28f;
                mesh.VisibilityRangeEndMargin = 2f;
                mesh.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self;
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    Material? src = mesh.Mesh.SurfaceGetMaterial(i);
                    bool isHead = src != null && src.ResourceName == "hero_head";
                    mesh.SetSurfaceOverrideMaterial(i, isHead ? headMat : bodyMat);
                    if (isHead)
                        headSurfaces++;
                }
            }

            if (headSurfaces == 0)
                GD.PushWarning("[ART-01] NPC 模型未找到 hero_head 表面，头部将吃身体图集");
        }
    }
}


