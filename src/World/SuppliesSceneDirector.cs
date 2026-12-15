using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using DormitoryNotes.NPC;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 第二天下午的「领被褥」场（v0.2，2026-12-15）。
    ///
    /// 触发：day2 第一次进入 FreeTime（放学后），一次性。
    /// 为什么不做成场景 NPC：宿舍楼前暂时没有后勤老师这个角色，
    /// 为一场戏建一个人物资产会牵动 NPC 数量与锚点表；先用叙述场播，
    /// 等 P0-18 场景补建时再决定要不要给他一个实体。
    /// </summary>
    public partial class SuppliesSceneDirector : Node
    {
        public const string DialogueId = "dlg_issue_supplies";
        public const string SceneNpcId = "issue_supplies";

        private DialogueSystem? _dialogue;
        private NPCData? _npc;
        private bool _done;

        public void Configure(DialogueSystem dialogue, DialogueData? data)
        {
            _dialogue = dialogue;
            if (data == null)
                return;

            _npc = new NPCData
            {
                NpcId = SceneNpcId,
                DisplayName = "后勤老师",
                DefaultDialogue = data,
            };
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            if (_done || e.NewPeriod != TimePeriod.FreeTime)
                return;

            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing || gm.CurrentDay != 2)
                return;

            RelationshipSystem? rel = RelationshipSystem.Instance;
            if (rel != null && rel.IsHookDone(DialogueId))
            {
                _done = true;
                return;
            }

            if (_dialogue == null || _npc == null || _dialogue.IsActive)
                return;

            _done = true;
            _dialogue.StartDialogue(_npc);
            rel?.MarkHookDone(DialogueId); // 进场即记，避免中途退出后反复触发
            GD.Print("[Supplies] day2 放学：领被褥场开播");
        }
    }
}