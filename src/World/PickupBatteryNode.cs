using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 可拾取电池（P7 批 3f：源仓 SceneSetupTool.CreateBattery 直译——校内三处+
    /// 墙外一处奖励翻墙探索）。交互即入背包（InventorySystem.Add("battery")）；
    /// 一次性拾取（拾取后隐藏本体，重复交互提示已空）。
    /// </summary>
    public partial class PickupBatteryNode : InteractableObject
    {
        private ItemData? _item;
        private string _pickNotice = "";
        private bool _taken;

        public void Configure(ItemData? item, string prompt, string pickNotice)
        {
            _item = item;
            _pickNotice = pickNotice;
            SetPromptText(prompt);
        }

        public override void Interact(Node interactor)
        {
            if (_taken)
            {
                EventBus.Publish(new NoticeEvent("这里已经空了。"));
                return;
            }

            // 玩家根（InteractionSystem P1b 口径传入）→ 背包子件
            var inventory = interactor.GetNodeOrNull<Player.InventorySystem>("InventorySystem");
            if (inventory == null || !inventory.Add(_item))
            {
                EventBus.Publish(new NoticeEvent("背包满了，装不下。"));
                return;
            }

            _taken = true;
            Visible = false;
            SetEnabled(false);
            EventBus.Publish(new NoticeEvent(_pickNotice));
        }
    }
}
