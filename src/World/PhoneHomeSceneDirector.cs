using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using DormitoryNotes.NPC;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 第六天放学 · 传达室电话（v0.2，2026-12-15）：一次性叙述场。
    /// 老陈喊人、林晓接电话、母亲问三句。给传达室一个"被使用"的理由，
    /// 也给月底的钱紧埋一笔（三分钟一毛五）。
    /// </summary>
    public partial class PhoneHomeSceneDirector : Node
    {
        public const string DialogueId = "dlg_phone_home";
        public const string SceneNpcId = "phone_home";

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
                DisplayName = "老陈",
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
            if (gm == null || gm.CurrentState != GameState.Playing || gm.CurrentDay != 6)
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
            rel?.MarkHookDone(DialogueId);
            GD.Print("[PhoneHome] day6 放学：传达室电话场开播");
        }
    }
}