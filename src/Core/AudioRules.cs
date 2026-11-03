namespace DormitoryNotes.Core
{
    /// <summary>
    /// 音频纯逻辑（F-0012，TestingStrategy §4.1，P1f 余项第 23 批直迁）：
    /// 压抑阶段→快照名（TechArch §7.1 映射）、昼夜判定、各总线目标增益、
    /// 臆想心理音的音量包络。AudioManager 只做订阅与播放，
    /// 所有"该多响/该换什么"的判断在这里，xUnit 可穷举。
    /// </summary>
    public static class AudioRules
    {
        /// <summary>快照命名沿用 PressureStage 枚举（AC1；代码总线回退路径同表复用）。</summary>
        public static string SnapshotName(PressureStage stage)
        {
            switch (stage)
            {
                case PressureStage.Normal: return "Snapshot_Normal";
                case PressureStage.Unease: return "Snapshot_Unease";
                case PressureStage.Distortion: return "Snapshot_Distortion";
                case PressureStage.Collapse: return "Snapshot_Collapse";
                case PressureStage.Abyss: return "Snapshot_Abyss";
                default: return "Snapshot_Normal";
            }
        }

        /// <summary>
        /// 环境底噪的昼夜判定（绝对分钟）：18:30 起入夜、06:30 前仍算夜——
        /// 与作息表的晚自习结束/起床点对齐，避免"天没亮就鸟叫"。
        /// </summary>
        public static bool IsNightForAmbience(int minuteOfDay)
        {
            return minuteOfDay >= 18 * 60 + 30 || minuteOfDay < 6 * 60 + 30;
        }

        /// <summary>总线目标增益（线性 0..1）：随压抑阶段——环境声渐弱（"正常音消失"），SFX 保持可辨。</summary>
        public static float AmbienceGain(PressureStage stage)
        {
            switch (stage)
            {
                case PressureStage.Normal: return 0.9f;
                case PressureStage.Unease: return 0.8f;
                case PressureStage.Distortion: return 0.68f;
                case PressureStage.Collapse: return 0.55f;
                case PressureStage.Abyss: return 0.45f;
                default: return 0.9f;
            }
        }

        public static float SfxGain(PressureStage stage)
        {
            switch (stage)
            {
                case PressureStage.Normal: return 0.85f;
                case PressureStage.Unease: return 0.88f;
                case PressureStage.Distortion: return 0.92f;
                case PressureStage.Collapse: return 0.96f;
                case PressureStage.Abyss: return 1.0f;
                default: return 0.85f;
            }
        }

        /// <summary>
        /// 臆想心理音（心跳/低语）的压抑阶段渐强系数（AC3/AC4）。
        /// 上限刻意不超过 0.6、也不盖正常音效总线起点：音量低、不跳脸（基调铁律）。
        /// 世界声健康的阶段恒低于环境增益（可被盖过）；深层环境自退到低位，
        /// 心理音相对凸显正是"渐强"的题中之义。
        /// </summary>
        public static float DelusionGain(PressureStage stage)
        {
            switch (stage)
            {
                case PressureStage.Normal: return 0.25f;
                case PressureStage.Unease: return 0.35f;
                case PressureStage.Distortion: return 0.45f;
                case PressureStage.Collapse: return 0.55f;
                case PressureStage.Abyss: return 0.6f;
                default: return 0.25f;
            }
        }
    }
}
