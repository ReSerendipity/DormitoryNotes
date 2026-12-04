using Godot;

namespace DormitoryNotes.World
{
    /// <summary>
    /// P9 画质档（2026-11-18 拍板：默认高档）。
    /// A 批只落地静态默认值；设置面板/持久化归 P9-D（AUD-708），本类预留 Current
    /// 供后续运行时切换。低档回到「只天空/tonemap」的保守口径。
    /// </summary>
    public enum VisualQuality
    {
        Low,
        Medium,
        High,
    }

    public static class VisualQualitySettings
    {
        public static VisualQuality Current { get; set; } = VisualQuality.High;

        public static bool SsaoEnabled => Current != VisualQuality.Low;
        // P9 性能批（2026-11-19）：SSIL 在 1920×1080 核显上实测约 -5.4 fps
        // （40.4→46.0），高档改为 SSAO-only；参数保留，后续换硬件可单独复查。
        public static bool SsilEnabled => false;
        // Android 真机（realme RMX5010 / Mali）实测：体积雾在移动端会把天空
        // 撕成大块三角 froxel，且帧率成本高；移动端统一关闭，雾仍由指数雾承担。
        public static bool VolumetricFogEnabled =>
            Current == VisualQuality.High && !OS.HasFeature("mobile");

        public static float FogSkyAffect =>
            Current == VisualQuality.Low || OS.HasFeature("mobile") ? 0f : 0.05f;
        public static float FogHeight => Current == VisualQuality.Low ? 0f : 2.0f;
        public static float FogHeightDensity => Current == VisualQuality.Low ? 0f : 0.030f;
        public static float FogAerialPerspective => Current == VisualQuality.Low ? 0f : 0.30f;

        /// <summary>环境侧：SSAO/SSIL/高度雾/体积雾/阴影质量。</summary>
        public static void ApplyEnvironment(Environment env)
        {
            env.SsaoEnabled = SsaoEnabled;
            env.SsaoRadius = 1.2f;
            env.SsaoIntensity = 2.0f;
            env.SsaoPower = 1.5f;
            env.SsaoDetail = 0.5f;
            env.SsaoHorizon = 0.06f;
            env.SsaoSharpness = 0.98f;
            env.SsaoLightAffect = 0.2f;

            env.SsilEnabled = SsilEnabled;
            env.SsilRadius = 2.0f;
            env.SsilIntensity = 1.2f;
            env.SsilSharpness = 0.98f;
            env.SsilNormalRejection = 0.95f;

            env.VolumetricFogEnabled = VolumetricFogEnabled;
            if (VolumetricFogEnabled)
            {
                env.VolumetricFogDensity = 0.013f;
                env.VolumetricFogAnisotropy = 0.60f;
                env.VolumetricFogLength = 40f;
                env.VolumetricFogSkyAffect = 0.02f;
            }

            ApplyFog(env);
        }

        /// <summary>EnvironmentManager 每帧调用：只写雾的视觉层，不碰密度基线。</summary>
        public static void ApplyFog(Environment env)
        {
            env.FogSkyAffect = FogSkyAffect;
            env.FogHeight = FogHeight;
            env.FogHeightDensity = FogHeightDensity;
            env.FogAerialPerspective = FogAerialPerspective;
            env.VolumetricFogEnabled = VolumetricFogEnabled;
        }

        /// <summary>太阳侧：软阴影与级联；低档保留 2 splits。</summary>
        public static void ApplySun(DirectionalLight3D sun)
        {
            // 2026-12-03 真机：4 splits / 70 m 的 shadow pass 占整帧 dc 约 2/3
            // （PC A/B 1225→421，关阴影少 804 dc）；Android 统一收到 2 splits / 55 m，
            // 保留近景投影，换掉远景第 3/4 级联。PC 高档口径不变。
            bool mobile = OS.HasFeature("mobile");
            sun.DirectionalShadowMode = Current == VisualQuality.Low || mobile
                ? DirectionalLight3D.ShadowMode.Parallel2Splits
                : DirectionalLight3D.ShadowMode.Parallel4Splits;
            sun.DirectionalShadowBlendSplits = true;
            sun.LightAngularDistance = 1.5f;
            sun.ShadowBias = 0.05f;
            sun.ShadowNormalBias = 1.5f;
            sun.ShadowBlur = 1.2f;
            // P9 性能：校园纵深约 100m，但玩家视野内 80m 足够；把 4 splits 的
            // 覆盖从默认 100m 收到 80/55/35，省阴影光栅与采样。
            sun.DirectionalShadowMaxDistance = mobile
                ? (Current == VisualQuality.Low ? 35f : 55f)
                : Current switch
                {
                    VisualQuality.High => 70f,
                    VisualQuality.Medium => 55f,
                    _ => 35f,
                };
            sun.DirectionalShadowFadeStart = 0.92f;
        }
    }
}
