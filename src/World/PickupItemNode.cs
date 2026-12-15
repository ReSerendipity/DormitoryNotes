using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using System.Collections.Generic;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 通用地面拾取件（P0-08，2026-12-14）：安宁之物（童年照片/家书/旧票根/护身符）
    /// 原来只活在物品表里，场景中没有投放点——玩家听得到"压抑值可以降"，却一件也拿不到。
    ///
    /// 与 <see cref="PickupBatteryNode"/> 的差别只有一条：拾取状态随档落盘
    /// （<see cref="SaveData.TakenPickupIds"/>）。电池是消耗品，重开复活无所谓；
    /// 安宁之物是每人一件的旧物，读档后原地再长一个、背包里还有一个，等于无限减压。
    /// </summary>
    public partial class PickupItemNode : InteractableObject
    {
        private ItemData? _item;
        private string _pickNotice = "";
        private string _pickupId = "";
        private bool _taken;

        public void Configure(ItemData? item, string prompt, string pickNotice, string pickupId)
        {
            _item = item;
            _pickNotice = pickNotice;
            _pickupId = pickupId;
        SetPromptText(prompt);
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void Interact(Node interactor)
        {
            if (_taken)
            {
                EventBus.Publish(new NoticeEvent("这里已经空了。"));
                return;
            }

            var inventory = interactor.GetNodeOrNull<Player.InventorySystem>("InventorySystem");
            if (inventory == null || !inventory.Add(_item))
            {
                EventBus.Publish(new NoticeEvent("背包满了，装不下。"));
                return;
            }

            MarkTaken();
            EventBus.Publish(new NoticeEvent(_pickNotice));
        }

        private void MarkTaken()
        {
            _taken = true;
            Visible = false;
            SetEnabled(false);
        }

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null || !_taken || string.IsNullOrEmpty(_pickupId))
                return;

            e.Data.TakenPickupIds ??= new List<string>();
            if (!e.Data.TakenPickupIds.Contains(_pickupId))
                e.Data.TakenPickupIds.Add(_pickupId);
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data == null || string.IsNullOrEmpty(_pickupId))
                return;

            bool taken = e.Data.TakenPickupIds != null && e.Data.TakenPickupIds.Contains(_pickupId);
            if (taken)
            {
                MarkTaken();
            }
            else
            {
                // 读一个早于拾取的档：东西应该还在
                _taken = false;
                Visible = true;
                SetEnabled(true);
            }
        }
    }
}