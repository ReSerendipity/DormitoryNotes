using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 压抑事件表 ×4（P7 批 3e-3，2026-11-18；GDD §13 待填①「压抑事件表」的最小充分实现）：
    /// 各压抑阶段首次进入时发一条标志性 Notice（日常向、可现实解释，GDD 三支柱口径）。
    /// 一次性（跨阶段回跳不重发）；事件文案初稿候审改。
    /// </summary>
    public partial class PressureMilestones : Node
    {
        private readonly HashSet<PressureStage> _seen = new();

        private static readonly Dictionary<PressureStage, string> Table = new()
        {
            [PressureStage.Unease] = "这两天总觉得走廊里有人，回头又没有。大概是最近太累了。",
            [PressureStage.Distortion] = "黑板上好像有一行字你看不清。揉揉眼，是粉笔灰的痕迹。",
            [PressureStage.Collapse] = "广播里的名字念得像你的。等你反应过来，那段已经过去了。",
            [PressureStage.Abyss] = "你数了数，今天跟你说的话加起来不到十句。操场的灯亮得很远。",
        };

        private static PressureMilestones? _instance;
        public static PressureMilestones? Instance => _instance;

        public override void _EnterTree()
        {
            _instance = this;
            EventBus.Subscribe<PressureStageChangedEvent>(OnStageChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<PressureStageChangedEvent>(OnStageChanged);
            if (_instance == this) _instance = null;
        }

        private void OnStageChanged(PressureStageChangedEvent e)
        {
            if (_seen.Contains(e.NewStage)
                || !Table.TryGetValue(e.NewStage, out string? text)
                || text is null)
                return;
            _seen.Add(e.NewStage);
            EventBus.Publish(new NoticeEvent(text));
        }

        /// <summary>新开局重置（事件表可重复体验）。</summary>
        public void ResetRuntime() => _seen.Clear();
    }
}
