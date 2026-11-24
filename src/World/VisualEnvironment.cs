using Godot;

namespace DormitoryNotes.World
{
    /// <summary>
    /// P9-A1 视觉环境工厂（零资产）：程序化天空 + AgX tonemap + Glow 初始口径。
    /// 天空 uniform 的逐分钟写回在 DayNightLighting.ApplySkybox；本类只负责资源与
    /// 初始参数，避免把场景搭建和昼夜曲线揉在一起。
    /// </summary>
    public static class VisualEnvironment
    {
        public const string SkyShaderPath = "res://src/Shaders/Sky.gdshader";

        public static Sky? CreateSky()
        {
            Shader? shader = GD.Load<Shader>(SkyShaderPath);
            if (shader == null)
            {
                GD.PushWarning($"[P9] sky shader not found: {SkyShaderPath}; fallback to BGMode.Color");
                return null;
            }

            var skyMaterial = new ShaderMaterial { Shader = shader };
            if (OS.HasFeature("mobile"))
            {
                // 真机（realme RMX5010）上天空噪声被 GPU 精度撕成大块三角面；
                // 移动端退到纯净渐变天，保留夕照破口与星月，桌面端仍用全云层。
                skyMaterial.SetShaderParameter("cloud_amount", 0.0f);
                skyMaterial.SetShaderParameter("meteor_amount", 0.0f);
            }

            return new Sky
            {
                SkyMaterial = skyMaterial,
                // 天空参数按分钟更新，Incremental 分帧烘焙 radiance，避免每帧重算。
                ProcessMode = Sky.ProcessModeEnum.Incremental,
                RadianceSize = Sky.RadianceSizeEnum.Size256,
            };
        }

        /// <summary>
        /// AgX 高光滚降比默认线性映射柔和；曝光/对比/饱和度先给保守值，
        /// 后续按 V1–V5 固定机位截图微调。C# 枚举名为 Environment.ToneMapper.Agx。
        /// </summary>
        public static void ApplyToneMapping(Environment env)
        {
            env.TonemapMode = Environment.ToneMapper.Agx;
            env.TonemapExposure = 1.0f;
            env.AdjustmentEnabled = true;
            env.AdjustmentBrightness = 1.0f;
            env.AdjustmentContrast = 1.18f;
            env.AdjustmentSaturation = 1.15f;
        }

        /// <summary>
        /// D6 延续：只补 Bloom，不让白墙/普通受光面进入光晕。
        /// 阈值 1.05 比原 1.2 略低，让灯头/窗光更早出光晕；强度与 bloom 仍压低。
        /// </summary>
        public static void ApplyGlow(Environment env)
        {
            env.GlowEnabled = true;
            env.GlowNormalized = true;
            env.GlowIntensity = 0.60f;
            env.GlowStrength = 1.0f;
            env.GlowBloom = 0.06f;
            env.GlowHdrThreshold = 1.05f;
            env.GlowHdrScale = 2.0f;
            env.GlowHdrLuminanceCap = 8.0f;
        }
    }
}
