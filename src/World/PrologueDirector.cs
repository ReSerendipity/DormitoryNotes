using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using DormitoryNotes.NPC;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 序章播放器（v0.2，2026-12-15）：新开局第一次进入 Playing 时播 <c>dlg_prologue</c>。
    ///
    /// 为什么单独做一层：序章没有场景 NPC（校门、教务处都是叙述），
    /// 不能挂 InteractionSystem，只能借 DialogueSystem 的"虚拟 NPC"通道播。
    /// 播放完把 <c>dlg_prologue</c> 记进 DoneHooks（随档落盘），读档/新周目不会重播。
    /// </summary>
    public partial class PrologueDirector : Node
    {
        public const string PrologueDialogueId = "dlg_prologue";
        public const string PrologueNpcId = "prologue";

        private DialogueSystem? _dialogue;
        private NPCData? _npc;
        private bool _attempted;

        /// <summary>装配：由 CampusSpike 把对话系统与序章数据注入（不反查私有字段）。</summary>
        public void Configure(DialogueSystem dialogue, DialogueData? data)
        {
            _dialogue = dialogue;
            if (data == null)
                return;

            _npc = new NPCData
            {
                NpcId = PrologueNpcId,
                DisplayName = "林晓",
                DefaultDialogue = data,
            };
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnStateChanged);
            EventBus.Subscribe<DialogueEndedEvent>(OnDialogueEnded);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnStateChanged);
            EventBus.Unsubscribe<DialogueEndedEvent>(OnDialogueEnded);
        }

        private void OnStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing)
                CallDeferred(nameof(TryPlay));
        }

        private void TryPlay()
        {
            if (_attempted || _dialogue == null || _npc == null)
                return;

            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing || _dialogue.IsActive)
                return;

            RelationshipSystem? rel = RelationshipSystem.Instance;
            if (rel != null && rel.IsHookDone(PrologueDialogueId))
            {
                _attempted = true;
                return;
            }

            _attempted = true;
            _dialogue.StartDialogue(_npc);
        }

        private void OnDialogueEnded(DialogueEndedEvent e)
        {
            if (e.NpcId != PrologueNpcId)
                return;

            RelationshipSystem? rel = RelationshipSystem.Instance;
            rel?.MarkHookDone(PrologueDialogueId);
            GD.Print("[Prologue] 序章播完，记入 DoneHooks");
        }
    }
}