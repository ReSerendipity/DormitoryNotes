using System.Collections.Generic;
using DormitoryNotes.Spike;
using Godot;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// B3a（2026-12-23）：室内门卫（保安）专属外观——复用真模 npc_lod_v1.glb（主角 v4 减面：
    /// 约 3 万 tri / 67 骨 / 7 动作 / 1.70m），不改 NpcRiggedVisual 的学生制服路径：
    ///   - 身体/头部走本类两份**共享缓存** ShaderMaterial（GeometryKit.SharedShader，全 6 名门卫同实例，
    ///     AUD-541 精神不破）：藏青保安制服（浅蓝衬衣领 + 深色领带 + 金色肩章/两列四颗金扣/左胸徽章 +
    ///     黑皮带金扣 + 黑皮鞋 + 背部装备包深色），头部沿用 v4 头部贴图 + 发色/肤色参数；
    ///   - 配件为 Blender 小件真模 GLB（npc_guard_cap_s60：大檐帽含帽墙/帽顶/帽舌/金帽带/帽徽；
    ///     npc_guard_baton_s60：手持夜光警棍含黑棍身/藏青握把/金箍/琥珀自发光下段），
    ///     顶点建在 npc_lod_v1 bind 模型空间，运行期经 BoneAttachment3D 绑到 Head / Right_Hand 骨骼
    ///     （随 idle 动画/巡逻转向一起动），材质全部走 GeometryKit 共享缓存（SolidCache）。
    ///   - 只负责外观；SecurityGuardNPC 的在岗显隐/巡逻/碰撞/AnimationPlayer 播放仍由 SecurityGuardNPC 管。
    /// </summary>
    public static class NpcGuardVisual
    {
        public const string ModelPath = "res://assets/art/models/npc/npc_lod_v1.glb";
        private const string CapPath = "res://assets/art/models/npc/npc_guard_cap_s60.glb";
        private const string BatonPath = "res://assets/art/models/npc/npc_guard_baton_s60.glb";

        private const string BodyTexturePath =
            "res://assets/art/models/avatar/ai_hero_v4_basecolor.jpg";
        private const string HeadTexturePath =
            "res://assets/art/models/avatar/ai_hero_v4_head_basecolor.png";

        /// <summary>与 NpcRiggedVisual 同口径的 28m 可见距离（室内走廊 11–12m，足够近景/巡更）。</summary>
        public const float VisibilityRangeEnd = 28f;
        public const float VisibilityRangeMargin = 2f;

        private const string BodyShaderCode = @"
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color;
uniform vec3 cloth_navy : source_color = vec3(0.075, 0.105, 0.175);
uniform vec3 cloth_trouser : source_color = vec3(0.042, 0.056, 0.100);
uniform vec3 shirt_color : source_color = vec3(0.62, 0.72, 0.84);
uniform vec3 tie_color : source_color = vec3(0.025, 0.03, 0.05);
uniform vec3 trim_gold : source_color = vec3(0.86, 0.68, 0.26);
uniform vec3 leather_black : source_color = vec3(0.020, 0.022, 0.030);
uniform vec3 pack_color : source_color = vec3(0.030, 0.035, 0.050);

varying vec3 model_pos;
varying vec3 model_nrm;

void vertex() {
    // 与 NpcRiggedVisual 同口径：蒙皮网格 VERTEX 为骨架单位（脚底 0 → 头顶 ≈1.0）
    model_pos = VERTEX;
    model_nrm = NORMAL;
}

void fragment() {
    vec3 tex = texture(albedo_tex, UV).rgb;
    float lum = dot(tex, vec3(0.2126, 0.7152, 0.0722));
    // 保留原布纹/褶皱明暗，压掉校服拼色图案：保安制服为整体藏青
    float detail = 0.88 + 0.22 * lum;

    // B3a 实测：npc_lod_v1 蒙皮后骨架模型空间（脚底 0 → 头顶 ≈1.0）里
    //   -X = 正面（面朝 -X）、+X = 背面（背包在后）、±Z = 左右（+Z = 角色左侧）、Y = 高度；
    // 与 NpcRiggedVisual 的屏幕袋不同，此处按实测轴写分区。
    float y = model_pos.y;
    float front_depth = -model_pos.x;
    float lat = model_pos.z;
    float front = smoothstep(0.015, 0.050, front_depth);
    float up = smoothstep(0.35, 0.65, model_nrm.y);

    vec3 col;
    float rough = 0.72;
    float metal = 0.0;

    if (y < 0.050) {
        // 黑皮鞋（鞋底略浅一点点）
        col = leather_black * (0.65 + 0.55 * lum);
        rough = 0.42;
    } else if (y < 0.470) {
        // 深藏青长裤
        col = cloth_trouser * detail;
    } else if (y < 0.505) {
        // 黑皮带 + 正面金色带扣
        col = leather_black * 1.5;
        rough = 0.42;
        if (front > 0.5 && abs(lat) < 0.036 && y > 0.478 && y < 0.502) {
            col = trim_gold;
            metal = 0.55;
            rough = 0.42;
        }
    } else {
        // 藏青保安制服上衣
        col = cloth_navy * detail;

        // 浅蓝衬衣 V 领 + 深色领带（正面胸前）
        float shirt_w = mix(0.022, 0.082, clamp((y - 0.742) / 0.075, 0.0, 1.0));
        bool chest = front > 0.4 && y > 0.738 && y < 0.822;
        if (chest && abs(lat) < shirt_w) {
            col = shirt_color * (0.85 + 0.25 * lum);
            rough = 0.62;
        }
        if (chest && abs(lat) < 0.015 && y < 0.812) {
            col = tie_color;
            rough = 0.55;
        }

        // 两列四颗金色纽扣
        if (front > 0.4 && y > 0.55 && y < 0.765) {
            for (int i = 0; i < 4; i++) {
                float by = 0.562 + float(i) * 0.055;
                float d = length(vec2(abs(lat) - 0.032, y - by));
                if (d < 0.0105) {
                    col = trim_gold;
                    metal = 0.55;
                    rough = 0.42;
                }
            }
        }

        // 金色肩章（仅肩顶朝上表面：y 0.768..0.822、|z| 0.058..0.158）
        if (up > 0.45 && y > 0.766 && y < 0.822 && abs(lat) > 0.058 && abs(lat) < 0.158) {
            col = trim_gold * (0.86 + 0.16 * lum);
            metal = 0.50;
            rough = 0.45;
        }

        // 左胸徽章（+Z 为角色左侧：金环 + 暗红芯）
        if (front > 0.4) {
            float dd = length(vec2(lat - 0.058, (y - 0.695) * 1.05));
            if (dd < 0.024) {
                col = trim_gold;
                metal = 0.55;
                rough = 0.42;
            }
            if (dd < 0.015) {
                col = vec3(0.55, 0.06, 0.06);
                metal = 0.20;
                rough = 0.40;
            }
        }

        // 背部装备包（+X 背面凸出一块）：深色帆布，不读成制服褶皱
        if (model_pos.x > 0.115 && y > 0.40 && y < 0.78) {
            col = pack_color * (0.8 + 0.4 * lum);
            metal = 0.0;
            rough = 0.86;
        }
    }

    ALBEDO = col;
    ROUGHNESS = rough;
    METALLIC = metal;
    SPECULAR = 0.35;
}
";

        private const string HeadShaderCode = @"
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color;
uniform float hair_roughness = 0.62;
uniform float skin_roughness = 0.70;
uniform vec3 hair_color : source_color = vec3(0.055, 0.055, 0.065);
uniform vec3 skin_tint : source_color = vec3(1.0, 0.95, 0.89);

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

        /// <summary>
        /// 建立门卫真模：npc_lod_v1 实例 + 保安制服/头部共享材质 + 大檐帽/夜光警棍骨骼挂件。
        /// 返回的节点尚未入树；调用方负责 Position/Rotation 并挂到 SecurityGuardNPC root 下（入树前）。
        /// </summary>
        public static Node3D? CreateModel()
        {
            if (!ResourceLoader.Exists(ModelPath))
            {
                GD.PushError("[B3a] 门卫真模缺失：" + ModelPath);
                return null;
            }
            PackedScene? packed = ResourceLoader.Load<PackedScene>(ModelPath);
            if (packed?.Instantiate() is not Node3D model)
            {
                GD.PushError("[B3a] 门卫真模实例化失败：" + ModelPath);
                return null;
            }
            model.Name = "GuardModel";
            ApplyUniform(model);
            AttachAccessories(model);
            if (model.FindChild("AnimationPlayer", true, false) is AnimationPlayer anim)
                ConfigureIdleLoop(anim);
            return model;
        }

        /// <summary>把 npc_lod_v1 的 hero_body / hero_head 表面换成共享的保安制服/头部材质。</summary>
        public static void ApplyUniform(Node3D model)
        {
            ShaderMaterial bodyMat = SharedBodyMaterial();
            ShaderMaterial headMat = SharedHeadMaterial();

            int headSurfaces = 0;
            foreach (Node node in model.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is not MeshInstance3D mesh || mesh.Mesh == null)
                    continue;

                mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
                mesh.VisibilityRangeEnd = VisibilityRangeEnd;
                mesh.VisibilityRangeEndMargin = VisibilityRangeMargin;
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
                GD.PushWarning("[B3a] 门卫模型未找到 hero_head 表面，头部将吃身体图集");
        }

        private static ShaderMaterial SharedBodyMaterial()
        {
            ShaderMaterial mat = GeometryKit.SharedShader("NpcGuardBodyUniform",
                new Shader { Code = BodyShaderCode });
            if (!mat.HasMeta("b3a_bound"))
            {
                Texture2D? bodyTex = GD.Load<Texture2D>(BodyTexturePath);
                if (bodyTex != null)
                    mat.SetShaderParameter("albedo_tex", bodyTex);
                mat.SetMeta("b3a_bound", true);
            }
            return mat;
        }

        private static ShaderMaterial SharedHeadMaterial()
        {
            ShaderMaterial mat = GeometryKit.SharedShader("NpcGuardHead",
                new Shader { Code = HeadShaderCode });
            if (!mat.HasMeta("b3a_bound"))
            {
                Texture2D? headTex = GD.Load<Texture2D>(HeadTexturePath);
                if (headTex != null)
                    mat.SetShaderParameter("albedo_tex", headTex);
                mat.SetShaderParameter("hair_color", new Vector3(0.055f, 0.055f, 0.065f));
                mat.SetShaderParameter("skin_tint", new Vector3(1.0f, 0.95f, 0.89f));
                mat.SetMeta("b3a_bound", true);
            }
            return mat;
        }

        /// <summary>
        /// 给 AnimationPlayer 准备一个循环 idle 副本（"guard_idle"，不改共享 glb 里的原始 idle 资源），
        /// SecurityGuardNPC 在岗时会优先播它；共用 glb 库只追加一次。
        /// </summary>
        public static void ConfigureIdleLoop(AnimationPlayer anim)
        {
            AnimationLibrary? lib = anim.GetAnimationLibrary("");
            if (lib == null || !lib.HasAnimation("idle") || lib.HasAnimation("guard_idle"))
                return;
            var copy = (Animation)lib.GetAnimation("idle").Duplicate();
            copy.LoopMode = Animation.LoopModeEnum.Linear;
            lib.AddAnimation("guard_idle", copy);
        }

        /// <summary>挂 Blender 小件：大檐帽 → Head 骨；夜光警棍 → Right_Hand 骨。</summary>
        public static void AttachAccessories(Node3D model)
        {
            Skeleton3D? skeleton = null;
            foreach (Node n in model.FindChildren("*", "Skeleton3D", true, false))
            {
                if (n is Skeleton3D s)
                {
                    skeleton = s;
                    break;
                }
            }
            if (skeleton == null)
            {
                GD.PushWarning("[B3a] 门卫模型没有 Skeleton3D，跳过大檐帽/警棍");
                return;
            }

            AttachAccessory(model, skeleton, "Head", "GuardCap", CapPath);
            AttachAccessory(model, skeleton, "Right_Hand", "GuardBaton", BatonPath);
        }

        private static void AttachAccessory(Node3D model, Skeleton3D skeleton,
            string boneName, string holderName, string glbPath)
        {
            int boneIdx = skeleton.FindBone(boneName);
            if (boneIdx < 0)
            {
                GD.PushWarning($"[B3a] 门卫骨架缺骨骼 {boneName}，跳过 {holderName}");
                return;
            }
            if (!ResourceLoader.Exists(glbPath))
            {
                GD.PushWarning("[B3a] 门卫配件 GLB 缺失：" + glbPath);
                return;
            }
            PackedScene? packed = ResourceLoader.Load<PackedScene>(glbPath);
            if (packed?.Instantiate() is not Node3D instance)
            {
                GD.PushWarning("[B3a] 门卫配件实例化失败：" + glbPath);
                return;
            }

            // 模型根 → Skeleton3D 的累计缩放（Armature 1.700085）：配件顶点建在模型米制空间，
            // 挂到骨骼局部空间需要 P_rest^-1 * S^-1（rest 姿态下整体变换回到单位阵，随骨骼动画刚体跟随）。
            float scale = 1f;
            for (Node? n = skeleton; n != null && n != model; n = n.GetParent())
            {
                if (n is Node3D n3)
                    scale *= n3.Scale.X;
            }

            var attachment = new BoneAttachment3D
            {
                Name = holderName + "Bone",
                BoneName = boneName,
            };
            var holder = new Node3D
            {
                Name = holderName + "Part",
                Transform = skeleton.GetBoneGlobalRest(boneIdx).AffineInverse()
                    * new Transform3D(Basis.FromScale(Vector3.One / Mathf.Max(scale, 0.0001f)),
                        Vector3.Zero),
            };
            attachment.AddChild(holder);
            skeleton.AddChild(attachment);

            var meshes = new List<MeshInstance3D>();
            foreach (Node n in instance.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (n is MeshInstance3D mi && mi.Mesh != null)
                    meshes.Add(mi);
            }
            foreach (MeshInstance3D mi in meshes)
            {
                string meshName = mi.Name.ToString();
                mi.GetParent()?.RemoveChild(mi);
                mi.Owner = null;
                mi.Transform = Transform3D.Identity;
                holder.AddChild(mi);
                mi.MaterialOverride = AccessoryMaterial(meshName);
                mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
                mi.VisibilityRangeEnd = VisibilityRangeEnd;
                mi.VisibilityRangeEndMargin = VisibilityRangeMargin;
                mi.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self;
            }
            instance.Free();
        }

        /// <summary>配件分区材质：全部走 GeometryKit 共享缓存（SolidCache，AUD-541 同口径）。</summary>
        private static Material AccessoryMaterial(string meshName)
        {
            switch (meshName)
            {
                case "GuardCap_Crown":
                    return GeometryKit.Glossy("GuardCapCrown", new Color(0.055f, 0.075f, 0.14f), 0.72f, 0.32f);
                case "GuardCap_Band":
                    return GeometryKit.Glossy("GuardCapBand", new Color(0.022f, 0.030f, 0.060f), 0.50f, 0.42f);
                case "GuardCap_Visor":
                    return GeometryKit.Glossy("GuardCapVisor", new Color(0.010f, 0.012f, 0.018f), 0.42f, 0.22f);
                case "GuardCap_Braid":
                case "GuardCap_Badge":
                case "GuardBaton_Collar":
                    return GeometryKit.Glossy("GuardGoldTrim", new Color(0.86f, 0.66f, 0.22f), 0.40f, 0.50f, 0.55f);
                case "GuardCap_BadgeCore":
                    return GeometryKit.Glossy("GuardBadgeCore", new Color(0.62f, 0.07f, 0.06f), 0.35f, 0.50f, 0.10f);
                case "GuardBaton_Shaft":
                    return GeometryKit.Glossy("GuardBatonShaft", new Color(0.025f, 0.028f, 0.035f), 0.60f, 0.30f);
                case "GuardBaton_Grip":
                    return GeometryKit.Glossy("GuardBatonGrip", new Color(0.08f, 0.10f, 0.16f), 0.75f, 0.30f);
                case "GuardBaton_Glow":
                    return GeometryKit.GlowWithBase("GuardBatonGlow",
                        new Color(0.95f, 0.45f, 0.10f), new Color(1f, 0.48f, 0.10f), 1.6f);
                default:
                    GD.PushWarning("[B3a] 未知门卫配件 mesh：{0}，使用兜底共享材质", meshName);
                    return GeometryKit.Solid("GuardAccessoryFallback", new Color(0.1f, 0.12f, 0.18f));
            }
        }
    }
}