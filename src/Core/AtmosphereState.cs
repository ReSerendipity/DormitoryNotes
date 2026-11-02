using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 大气状态汇总。三个来源各自只写自己的分量，
    /// 由 EnvironmentManager 统一合成写入渲染环境，避免相互覆盖：
    /// - BaselineFog / BaselineFogColor / BaselineAmbientColor：昼夜循环基线（DayNightLighting 按时间写入）
    /// - PressureFogBonus：压抑值附加雾（EnvironmentManager 按压抑值写入）
    /// - DelusionFogBonus：臆想临时雾（DelusionSystem 写入，自行衰减）
    ///
    /// Godot 迁移注记（P1c 第 9 批）：UnityEngine.Color→Godot.Color（纯托管 struct，
    /// 可进引擎外宿主）；合成消费者 EnvironmentManager 候后续批次（P1f 氛围批），
    /// 本批先落基线真源——DayNightLighting 写入侧与 Godot 侧读数口径就位。
    /// </summary>
    public static class AtmosphereState
    {
        public static float BaselineFog { get; set; } = 0.008f;

        /// <summary>昼夜基线雾色（美术 B 期）：深夜蓝黑、白天灰白——夜里雾色发奶白的根修。</summary>
        public static Color BaselineFogColor { get; set; } = new Color(0.55f, 0.58f, 0.62f, 1f);

        /// <summary>昼夜基线环境光色（美术 B 期）：夜不熄灯到伸手不见五指，白天敞亮。</summary>
        public static Color BaselineAmbientColor { get; set; } = new Color(0.45f, 0.5f, 0.58f, 1f);

        public static float PressureFogBonus { get; set; }
        public static float DelusionFogBonus { get; set; }

        /// <summary>距离失真显示倍率（F-0009，0-19 档）：1=真实。DelusionSystem 写、UI 距离指示读。</summary>
        public static float DelusionDistanceScale { get; set; } = 1f;

        public static float TotalFog => BaselineFog + PressureFogBonus + DelusionFogBonus;

        public static void Reset()
        {
            BaselineFog = 0.008f;
            BaselineFogColor = new Color(0.55f, 0.58f, 0.62f, 1f);
            BaselineAmbientColor = new Color(0.45f, 0.5f, 0.58f, 1f);
            PressureFogBonus = 0f;
            DelusionFogBonus = 0f;
            DelusionDistanceScale = 1f;
        }
    }
}
