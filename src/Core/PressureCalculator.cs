using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 压抑值纯逻辑计算。不依赖引擎 API，可脱离引擎测试。
    /// （源仓注释为「不依赖 Unity API」；Godot 侧唯一引擎调用点是 Mathf.Clamp，语义等价。）
    /// </summary>
    public static class PressureCalculator
    {
        /// <summary>
        /// 计算压抑值增量（含天气倍率）。
        /// ⚠️ TD-0009 标注：本方法当前无生产调用方——天气倍率（GDD §2.4）尚未实现，
        /// 日常自然增长走 PressureManager.OnDayChanged 的 AddPressure(_dailyBaseIncrease)。
        /// 天气系统落地前，这里是「与实现脱节」的死方法，勿据其推断生产压抑增长逻辑；
        /// 其分档/倍率口径若改动，须同步测试（tests/ 与 headless 断言两处均覆盖此方法）。
        /// </summary>
        public static float CalculatePressureIncrease(
            float baseIncrease,
            float weatherMultiplier,
            bool consecutiveLowSanity,
            int lowSanityDays)
        {
            float total = baseIncrease * weatherMultiplier;
            if (consecutiveLowSanity && lowSanityDays >= GameConstants.LowSanityConsecutiveDaysForPressurePenalty)
                total += 1f;
            return total;
        }

        /// <summary>
        /// 获取压抑值阶段。
        /// </summary>
        public static PressureStage GetStage(float pressureValue)
        {
            return pressureValue switch
            {
                < GameConstants.PressureNormalMax + 1    => PressureStage.Normal,
                < GameConstants.PressureUneaseMax + 1    => PressureStage.Unease,
                < GameConstants.PressureDistortionMax + 1 => PressureStage.Distortion,
                < GameConstants.PressureCollapseMax + 1   => PressureStage.Collapse,
                _                                     => PressureStage.Abyss
            };
        }

        /// <summary>
        /// 将压抑值 Clamp 到合法范围。
        /// </summary>
        public static float ClampPressure(float value)
        {
            return Mathf.Clamp(value, 0f, GameConstants.MaxPressure);
        }
    }
}
