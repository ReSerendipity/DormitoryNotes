using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 脏衣度纯逻辑（F-0013-B2，TestingStrategy §4.1）。回答三件事：
    /// 今天过完脏衣度涨到多少（封顶 100）、算不算"该被侧目"（阈值）、
    /// 今天该不该罚（脏且今日未罚——按绝对天记，读档回灌后依旧成立）。
    /// 数值节奏都在 GameConstants（DirtDailyGain/DirtPenaltyThreshold）。
    /// （P1c 第 9 批直迁；UnityEngine.Mathf.Min→Godot Mathf.Min；
    /// xUnit 见 tests/DirtRulesTests.cs。）
    /// </summary>
    public static class DirtRules
    {
        /// <summary>跨日累加脏衣度：+日增速，封顶 100。下限不动（洗衣归零走 Washed）。</summary>
        public static float NextDirt(float current)
        {
            return Mathf.Min(100f, current + GameConstants.DirtDailyGain);
        }

        /// <summary>达到"同学侧目"的脏衣度。</summary>
        public static bool IsDirty(float dirt)
        {
            return dirt >= GameConstants.DirtPenaltyThreshold;
        }

        /// <summary>
        /// 本日是否应施加社交减益：够脏 且 本日还没罚过。
        /// lastPenaltyDay=0 表示从未罚过（存档字段兜底 0 时第一天也可能罚，语义正确）。
        /// </summary>
        public static bool ShouldPenalizeToday(float dirt, int lastPenaltyDay, int today)
        {
            return IsDirty(dirt) && lastPenaltyDay != today;
        }
    }
}
