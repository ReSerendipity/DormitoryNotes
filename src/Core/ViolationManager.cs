using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 校规违规值。只增不减，累积到阈值触发处分。
    /// 设计意图：形成"规则约束 vs 探索收益"的张力——翻墙、夜游、逃课都有探索价值但有代价。
    /// Godot 迁移注记（P1a 第 5 批）：MonoBehaviour → Node；Mathf.Max → Godot Mathf。
    /// </summary>
    public partial class ViolationManager : Node
    {
        public int ViolationScore => _violationScore;

        [Export] private int _violationScore;

        // 翻墙日账（E2 结局判据）。会话级运行期账本，不入存档——与 endingReached 同口径；
        // 刻意独立于违规分：记墙不改分，处分语义零改动。
        private readonly Dictionary<int, int> _wallClimbByDay = new();

        /// <summary>
        /// 记一次违规。
        /// </summary>
        public void AddViolation(int amount, string reason)
        {
            if (amount <= 0)
                return;

            int oldScore = _violationScore;
            _violationScore += amount;

            EventBus.Publish(new ViolationChangedEvent(oldScore, _violationScore, reason));
        }

        /// <summary>
        /// 记一次翻墙出校（day 为 <see cref="GameManager.CurrentDay"/>）。
        /// 只记日账，不改违规分；非法日号（&lt;1）忽略。
        /// </summary>
        public void RecordWallClimb(int day)
        {
            if (day < 1)
                return;

            _wallClimbByDay.TryGetValue(day, out int count);
            _wallClimbByDay[day] = count + 1;
        }

        /// <summary>
        /// 闭区间 [fromDay, toDay] 内的翻墙次数；区间颠倒返回 0。
        /// 供结局 E2 的"期末周翻墙计数"使用。
        /// </summary>
        public int CountClimbsInDays(int fromDay, int toDay)
        {
            if (fromDay > toDay)
                return 0;

            int total = 0;
            foreach (KeyValuePair<int, int> pair in _wallClimbByDay)
            {
                if (pair.Key >= fromDay && pair.Key <= toDay)
                    total += pair.Value;
            }

            return total;
        }

        /// <summary>
        /// 当前处分等级（0=无，1=警告，2=禁足，3=家长谈话，4=留校察看）。
        /// </summary>
        public int PunishmentTier => TierForScore(_violationScore);

        /// <summary>
        /// 分数→处分等级映射的唯一来源。
        /// ViolationChangedEvent 与 PunishmentSystem 都经此换算，避免阈值在多处漂移。
        /// </summary>
        public static int TierForScore(int score)
        {
            return score switch
            {
                <= 5  => 0,
                <= 10 => 1,
                <= 15 => 2,
                <= 20 => 3,
                _     => 4
            };
        }

        /// <summary>
        /// 读档用：静默设定违规分。刻意不发 ViolationChangedEvent，
        /// 否则读档瞬间会把已有分数当成"新违规"再弹一次处分通知。
        /// 处分状态本身由 PunishmentSystem.ApplySave 还原。
        /// </summary>
        public void ApplySave(int score)
        {
            _violationScore = Mathf.Max(0, score);
        }

        public static string GetPunishmentName(int tier)
        {
            return tier switch
            {
                1 => "警告谈话",
                2 => "禁足",
                3 => "家长谈话",
                4 => "留校察看",
                _ => "无"
            };
        }
    }
}
