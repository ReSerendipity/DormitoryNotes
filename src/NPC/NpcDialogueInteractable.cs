using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// 命名 NPC 的对话交互入口。挂在带 StudentNPC 的根物体下
    /// （交互射线经父链从子物体碰撞体找到本组件——P1b InteractionSystem 先例）。
    /// 异常状态（面壁/死循环/恐慌/消失/缺席）的学生不可交谈——
    /// "它不像真人"首先体现在它不再回应你，为可疑度观察玩法留钩子。
    /// 同时把自己登记成跑腿交付锚点（F-0011），HUD 的"离他多远"才指得对。
    ///
    /// Godot 迁移注记（P1d 第 10 批）：MonoBehaviour→InteractableObject（Node3D）子类；
    /// NPCData 由 SO 改纯 C#（属性直读）；StudentNPC 引用挂载约定——同根下子节点，
    /// _Ready 经 FindDescendant 解析（Unity 同物体多组件的节点树等价）。
    /// </summary>
    public partial class NpcDialogueInteractable : InteractableObject
    {
        private NPCData? _npcData;
        private StudentNPC? _student;

        /// <summary>所配 NPC 数据（P2 场景接线段对账用只读口；Unity 侧为序列化字段）。</summary>
        public NPCData? NpcData => _npcData;

        /// <summary>由搭建工具写入身份与同根学生（节点树等价接线）。</summary>
        public void Configure(NPCData npcData, StudentNPC? student)
        {
            _npcData = npcData;
            _student = student;
        }

        public override void _Ready()
        {
            _student ??= FindDescendant<StudentNPC>(this);
            if (_npcData != null)
                ErrandAnchors.Register(ErrandAnchors.NpcKey(_npcData.NpcId), this);
        }

        public override void _ExitTree()
        {
            if (_npcData != null)
                ErrandAnchors.Unregister(ErrandAnchors.NpcKey(_npcData.NpcId), this);
        }

        public override void _Process(double delta)
        {
            var gm = GameManager.Instance;

            // 交互开启口径 = 在场且行为正常（Walk 行走 / Idle 原地静立；异常表现与缺席关闭）。
            // 原编码 `== Walk` 在命名 NPC 意外常驻 Walk 态时恰好成立；Idle 态引入后按本类
            // 头注释「异常状态的学生不可交谈」意图改为显式白名单（2026-11-18 P2 语义修复随改）。
            bool canTalk = gm != null &&
                           gm.CurrentState == GameState.Playing &&
                           _student != null &&
                           _student.IsPresentNormal;

            if (canTalk != IsEnabled)
                SetEnabled(canTalk);
        }

        public override void Interact(Node interactor)
        {
            if (_npcData == null)
                return;

            DialogueSystem.Instance?.StartDialogue(_npcData, this);
        }

        private static T? FindDescendant<T>(Node node) where T : class
        {
            if (node is T match)
                return match;
            foreach (var child in node.GetChildren())
            {
                if (child is Node n && FindDescendant<T>(n) is T found)
                    return found;
            }
            return null;
        }
    }
}
