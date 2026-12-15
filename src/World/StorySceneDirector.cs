using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using DormitoryNotes.NPC;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 通用一次性叙述场导演（v0.2，2026-12-15）。
    /// 取代 Prologue / Supplies / PhoneHome 三个几乎重复的导演：
    /// 每场配一个对话、一个日期、一个时段、一个显示名，到点自动播一次。
    /// 钩子记在 RelationshipSystem，播过不再播；同一天再进同时段也不重播。
    /// </summary>
    public partial class StorySceneDirector : Node
    {
        private DialogueSystem? _dialogue;
        private NPCData? _npc;
        private string _dialogueId = "";
        private int _day;
        private TimePeriod _period;
        private bool _done;

        public void Configure(DialogueSystem dialogue, DialogueData? data,
            string dialogueId, int day, TimePeriod period, string displayName)
        {
            _dialogue = dialogue;
            _dialogueId = dialogueId;
            _day = day;
            _period = period;
            if (data == null)
                return;

            _npc = new NPCData
            {
                NpcId = dialogueId,
                DisplayName = displayName,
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
            if (_done || e.NewPeriod != _period)
                return;

            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing || gm.CurrentDay != _day)
                return;

            RelationshipSystem? rel = RelationshipSystem.Instance;
            if (rel != null && rel.IsHookDone(_dialogueId))
            {
                _done = true;
                return;
            }

            if (_dialogue == null || _npc == null || _dialogue.IsActive)
                return;

            _done = true;
            _dialogue.StartDialogue(_npc);
            rel?.MarkHookDone(_dialogueId);
            GD.Print($"[StoryScene] {_dialogueId} day{_day} {_period} 开播");
        }
    }
}