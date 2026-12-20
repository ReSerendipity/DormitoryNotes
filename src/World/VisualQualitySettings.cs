using Godot;

namespace DormitoryNotes.World
{
    /// <summary>
    /// P9 画质档（2026-12-07 HQ-10：PC 默认 Medium，玩家可在设置里切 Low/Medium/High）。
    /// 低档回到「只天空/tonemap」的保守口径；中/高档保留阴影与雾的分级。
    /// 自动调档器只提示、不写 <see cref="Current"/>，画质选择权归玩家。
    /// </summary>
    public enum VisualQuality
    {
        Low,
        Medium,
        High,
    }

    public static class VisualQualitySettings
    {
        public const VisualQuality Default = VisualQuality.Medium;
        public static VisualQuality Current { get; set; } = Default;

        /// <summary>PC 3D 渲染比例：Low 收到 0.8，Medium/High 保持项目基线 0.9。</summary>
        public static float RenderScale => Current == VisualQuality.Low ? 0.8f : 0.9f;

        /// <summary>设置面板循环顺序 Low → Medium → High → Low。</summary>
        public static VisualQuality Next(VisualQuality quality)
        {
            return quality switch
            {
                VisualQuality.Low => VisualQuality.Medium,
                VisualQuality.Medium => VisualQuality.High,
                _ => VisualQuality.Low,
            };
        }

        /// <summary>配置值解析；空/损坏回退到默认 Medium，不使用 Enum 的 0 默认值。</summary>
        public static VisualQuality Parse(string? value, VisualQuality fallback = Default)
        {
            return System.Enum.TryParse(value, true, out VisualQuality parsed)
                   && System.Enum.IsDefined(typeof(VisualQuality), parsed)
                ? parsed
                : fallback;
        }

        public static string DisplayName(VisualQuality quality)
        {
            return quality switch
            {
                VisualQuality.Low => "低",
                VisualQuality.Medium => "中",
                _ => "高",
            };
        }

        /// <summary>设置按钮文案：画质：低 / 画质：中 / 画质：高。</summary>
        public static string ButtonLabel(VisualQuality quality)
        {
            return $"画质：{DisplayName(quality)}";
        }

        /// <summary>把当前档位应用到世界环境、太阳与 PC 3D 渲染比例；移动端比例交给 DRS。</summary>
        public static void ApplyRuntime(Node root)
        {
            if (root == null || !GodotObject.IsInstanceValid(root))
                return;

            var worldEnv = root.FindChild("WorldEnvironment", true, false) as WorldEnvironment;
            var sun = root.FindChild("SunLight", true, false) as DirectionalLight3D;
            if (worldEnv?.Environment != null)
                ApplyEnvironment(worldEnv.Environment);
            if (sun != null)
                ApplySun(sun);
            ApplyRenderScale(root.GetViewport());
        }

        /// <summary>PC 渲染比例；移动端由 DynamicResolution 独占，避免两套缩放互抢。</summary>
        public static void ApplyRenderScale(Viewport? viewport)
        {
            if (viewport == null || OS.HasFeature("mobile"))
                return;
            viewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
            viewport.Scaling3DScale = RenderScale;
        }

        public static bool SsaoEnabled => SsaoEnabledFor(Current, OS.HasFeature("mobile"));

        /// <summary>VIS-02：Medium/High 保留 PostGrade；Low 只留天空/tonemap。</summary>
        public static bool PostGradeEnabled => Current != VisualQuality.Low;

        /// <summary>VIS-04：Forward Mobile 不支持 SSAO/SSIL；移动端无论档位都关。</summary>
        public static bool SsaoEnabledFor(VisualQuality quality, bool mobile)
        {
            return quality != VisualQuality.Low && !mobile;
        }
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

        /// <summary>
        /// VIS-02：阴影级联数。High 保留 4 splits；Medium 降到 2 splits（55m 内近景
        /// 投影保留，远景级联省掉）；Low/移动端同样 2 splits。
        /// </summary>
        public static int ShadowSplitCountFor(VisualQuality quality, bool mobile)
        {
            return quality == VisualQuality.High && !mobile ? 4 : 2;
        }

        /// <summary>太阳侧：软阴影与级联；低档保留 2 splits。</summary>
        public static void ApplySun(DirectionalLight3D sun)
        {
            // 2026-12-03 真机：4 splits / 70 m 的 shadow pass 占整帧 dc 约 2/3
            // （PC A/B 1225→421，关阴影少 804 dc）；Android 统一收到 2 splits / 55 m，
            // 保留近景投影，换掉远景第 3/4 级联。PC 高档口径不变。
            bool mobile = OS.HasFeature("mobile");
            // Low 档在核显 1920 画布上仍只有 30–40fps；阴影 pass 占整帧 dc
            // 约 2/3（P9 A/B 1225→421），直接关掉换帧率，Medium/High 不动。
            sun.ShadowEnabled = Current != VisualQuality.Low;
            sun.DirectionalShadowMode = ShadowSplitCountFor(Current, mobile) == 2
                ? DirectionalLight3D.ShadowMode.Parallel2Splits
                : DirectionalLight3D.ShadowMode.Parallel4Splits;
            sun.DirectionalShadowBlendSplits = true;
            // P0-1（2026-12-20）：LightAngularDistance > 0 会切到 PCSS 软阴影路径；
            // 05:30 低仰角太阳（仰角 ~10°）照到竖直山墙属掠射，PCSS 的遮挡体搜索在
            // 这种角度下逐 texel 抖动——山墙檐口阴影带出现白色点阵 + 锯齿状缺口
            // （site_office / site_broadcast_room 实拍；bias 0.05→2.0、normal bias
            // 0.3→3.0、atlas 4096→8192 均无改善，angular 0.3~0.5 仍留锯齿）。
            // 置 0 回退到 PCF（ShadowBlur=1.2 保留边缘柔和），点阵与锯齿消失；
            // 阴影仍由 2/4 splits 出，既有宿舍/教学楼/食堂机位无回退。
            sun.LightAngularDistance = 0f;
            sun.ShadowBias = 0.05f;
            sun.ShadowNormalBias = 1.5f;
            sun.ShadowBlur = 1.2f;
            // P1-3（2026-12-21）：PCF 软阴影滤波质量（渲染服务器全局档，等价 project setting
            // rendering/lights_and_shadows/directional_shadow/soft_shadow_filter_quality）。
            // 默认 Soft Low(2) 的旋转采样在「掠射角阴影边界压亮面」处落成十字点阵——
            // 宣传栏雨檐 → 白板面的阴影过渡带（--board-probe 逐档实测：Hard 阶梯锯齿、
            // SoftLow 点阵、SoftMedium 残余、SoftHigh 平滑无点阵；q5 同观感但采样更多；
            // 关阴影/改 bias/normal bias/atlas 8192/收 ShadowBlur 0.5 均无效）。
            // 桌面 Medium/High 提到 SoftHigh（全局只此一处赋值，ApplyRuntime 启动与切档都会走到）；
            // 移动端保持 SoftLow —— --p22-perf A/B（核显）SoftHigh 约 +4~8ms/帧
            // （lows avg 18.7~24.4 → 27.6~27.8ms），手机端不为这条桌面验收带代价。
            RenderingServer.DirectionalSoftShadowFilterSetQuality(
                mobile || Current == VisualQuality.Low
                    ? RenderingServer.ShadowQuality.SoftLow
                    : RenderingServer.ShadowQuality.SoftHigh);
            // P9 性能：校园纵深约 100m，但玩家视野内 80m 足够；把 4 splits 的
            // 覆盖从默认 100m 收到 80/55/35，省阴影光栅与采样。
            sun.DirectionalShadowMaxDistance = mobile
                ? (Current == VisualQuality.Low ? 35f : 55f)
                : Current switch
                {
                    VisualQuality.High => 70f,
                    VisualQuality.Medium => 20f,
                    _ => 35f,
                };
            sun.DirectionalShadowFadeStart = 0.92f;
        }
    }
}
