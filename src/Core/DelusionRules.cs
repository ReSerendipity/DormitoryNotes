using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 臆想种类（F-0009）。顺序与理智深度大致对应，但真正的门控看下面两张表。
    /// </summary>
    public enum DelusionType
    {
        Whisper,        // 幻听（低理智门槛）
        PeripheralFog,  // 边缘视野干扰（轻雾）
        GhostFigure,    // 多余人影
        FakeDoor,       // 假门（视觉叠加，真墙永远在身后）
        FakeQuest,      // 假任务（经 QuestManager 裁决显示）
        FaceBlur,       // NPC 面目模糊
        SpaceWarp,      // 距离失真（HUD 读数虚报，走近/静止即恢复）
    }

    /// <summary>
    /// 臆想纯逻辑（TestingStrategy §4.1：可测的留纯逻辑）。回答三件事：
    /// ① 哪个（理智档 × 压抑阶段）组合允许哪类出现——GDD §5.3 分档 + AC3"Normal/Unease 不出重度"；
    /// ② 揭穿后的冷却（绝对游戏分钟，跨午夜单调递增不用回绕比较）；
    /// ③ 0-19 档距离失真幅度——recover 衰减到 1 即显示恢复真值，"恢复即揭穿"。
    /// DelusionSystem 只做事件驱动与生成/消散，裁决全在这里，xUnit 可穷举。
    /// Godot 迁移注记（P2 直迁批，第 36 批）：随 DelusionSystem 接入补迁（纯函数逐字直迁）。
    /// </summary>
    public static class DelusionRules
    {
        /// <summary>重度臆想集合：压抑 Normal/Unease 阶段整族不出现（AC3 硬门槛）。</summary>
        public static readonly HashSet<DelusionType> SevereTypes = new()
        {
            DelusionType.GhostFigure, DelusionType.FakeDoor,
            DelusionType.FakeQuest, DelusionType.FaceBlur, DelusionType.SpaceWarp,
        };

        /// <summary>理智档下限（GDD §5.3）：SanityTier 枚举序就是由浅入深。</summary>
        public static bool TierAllows(DelusionType type, SanityTier tier)
        {
            switch (type)
            {
                case DelusionType.Whisper:
                case DelusionType.PeripheralFog:
                    return tier >= SanityTier.Uneasy;
                case DelusionType.GhostFigure:
                case DelusionType.FakeDoor:
                    return tier >= SanityTier.Disturbed;
                case DelusionType.FakeQuest:
                case DelusionType.FaceBlur:
                    return tier >= SanityTier.Critical;
                case DelusionType.SpaceWarp:
                    return tier >= SanityTier.Breaking;
                default:
                    return false;
            }
        }

        /// <summary>压抑阶段门：Normal/Unease 只出轻度（幻听/边缘干扰）。</summary>
        public static bool StageAllows(DelusionType type, PressureStage stage)
        {
            if ((stage == PressureStage.Normal || stage == PressureStage.Unease) &&
                SevereTypes.Contains(type))
                return false;

            return true;
        }

        public static bool CanAppear(DelusionType type, SanityTier tier, PressureStage stage)
        {
            return TierAllows(type, tier) && StageAllows(type, stage);
        }

        /// <summary>天+当日分钟 → 绝对游戏分钟（单调递增，冷却比较不用管跨午夜回绕）。</summary>
        public static int AbsoluteMinute(int day, int minuteOfDay)
        {
            return day * GameConstants.MinutesPerDay + minuteOfDay;
        }

        /// <summary>该类型是否仍在揭穿冷却内（until 为绝对游戏分钟，0 表示从未冷却）。</summary>
        public static bool OnCooldown(int untilAbsoluteMinute, int nowAbsoluteMinute)
        {
            return nowAbsoluteMinute < untilAbsoluteMinute;
        }

        /// <summary>
        /// 距离失真显示倍率（AC2 雏形）：Breaking 档（理智 0-19）内随理智下降线性增大，
        /// 上限 1+maxExaggeration；recover（0..1）由"原地静止/真距离已很近"驱动衰减——
        /// recover=1 时恒为 1，HUD 回到真实读数，玩家亲眼完成揭穿。
        /// </summary>
        public static float WarpScale(float sanity, float recover, float maxExaggeration)
        {
            const int breakingBand = 20; // SanityTier.Breaking 覆盖 0-19（与 SanityManager 分档表一致）
            float depth = Mathf.Clamp(1f - sanity / breakingBand, 0f, 1f);
            return 1f + maxExaggeration * depth * (1f - Mathf.Clamp(recover, 0f, 1f));
        }
    }
}
