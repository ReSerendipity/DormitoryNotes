using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 环境线索观察点（P7 批 3c）：交互即收集假线索（臆想可解释）。
    /// 重复交互走「已看过」提示（Collect 幂等返回 false 分支）。
    /// </summary>
    public partial class EnvClueNode : InteractableObject
    {
        private string _clueId = "";
        private string _notice = "";

        public void Configure(string clueId, string prompt, string notice)
        {
            _clueId = clueId;
            _notice = notice;
            SetPromptText(prompt);
        }

        public override void Interact(Node interactor)
        {
            bool first = ClueSystem.Instance?.Collect(_clueId) ?? false;
            string message = first
                ? _notice + "\n（线索已记录）"
                : "这条你已经看过了。";
            EventBus.Publish(new NoticeEvent(message));
        }
    }
}
