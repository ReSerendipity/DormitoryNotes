using System.Collections.Generic;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 一次压抑值变动（F-0008 AC5 的验收凭据）。
    /// </summary>
    public readonly struct PressureChange
    {
        /// <summary>实际生效增量，可为负。被上限/下限削掉的部分不计入。</summary>
        public readonly float Delta;

        /// <summary>变动后的压抑值。</summary>
        public readonly float ValueAfter;

        /// <summary>变动来源（"自然流逝"/"被黑影接触"/物品名等）。</summary>
        public readonly string Reason;

        /// <summary>发生在第几天。无 GameManager 时为 0（直测路径）。</summary>
        public readonly int Day;

        public PressureChange(float delta, float valueAfter, string reason, int day)
        {
            Delta = delta;
            ValueAfter = valueAfter;
            Reason = reason;
            Day = day;
        }
    }

    /// <summary>
    /// 压抑值变动的环形记录。
    ///
    /// 存在理由：压抑值设计上"总体不可逆上升"，所以唯一值得回看的是**降下来的那几条**——
    /// 没有这份记录，玩家与开发者都无法分辨"安宁之物真的起效了"还是"恰好没涨"。
    /// 刻意只留最近若干条：整学期历史没有分析价值，却会把 Debug 面板挤满。
    /// 纯逻辑、不依赖引擎节点，测试可直接喂序列断言。
    /// </summary>
    public sealed class PressureLog
    {
        /// <summary>最多保留条数。DebugTool 面板显示其中最近 4 条。</summary>
        public const int Capacity = 8;

        private readonly List<PressureChange> _entries = new List<PressureChange>(Capacity);

        public IReadOnlyList<PressureChange> Entries => _entries;
        public int Count => _entries.Count;

        public void Record(PressureChange change)
        {
            _entries.Add(change);

            if (_entries.Count > Capacity)
                _entries.RemoveAt(0);
        }

        public void Clear()
        {
            _entries.Clear();
        }
    }
}
