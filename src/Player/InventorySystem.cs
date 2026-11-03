using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// 背包系统。挂在玩家物体上，管理物品格列表（同物品自动堆叠）。
    /// 业务层不引用 UI：一切变化经 EventBus 通知；UI（InventoryPanel，候子批 5）只调用公开命令 API。
    /// 效果分派集中在此（ItemUseEffect → Flashlight/PlayerStats/SanityManager），
    /// 物品本身是纯数据，不挂行为。
    /// 同时是全局的物品持有者（IItemCarrier）：跑腿交接按稳定 id 计数与扣减，
    /// Core 侧只认接口，不反向引用本程序集（TechArchitecture §12.2）。
    ///
    /// Godot 迁移注记（P1e 第 11 批）：MonoBehaviour→Node；Instance 单例先例同
    /// MoneySystem（_Ready/_ExitTree 置位）；GetComponent&lt;Flashlight/PlayerStats&gt;
    /// 同物体组件直读 → 父节点子树懒找（P1b 挂载约定：本类挂 Player 根下）；
    /// SceneSetupProbe.HasInventory 不迁移（P1a 注记先例）；
    /// OnApplySave 的 ItemCatalog 未接线报错语义保留（生产接线候场景批/BindCatalog）。
    /// xUnit 见 tests/InventorySystemTests.cs（源仓 EditMode 19 用例语义全转）。
    /// </summary>
    public partial class InventorySystem : Node, IItemCarrier
    {
        public static InventorySystem? Instance { get; private set; }

        [Export] private int _capacity = 6;
        private readonly List<Slot> _slots = new();
        private ItemCatalog? _catalog;

        public sealed class Slot
        {
            public ItemData? Item;
            public int Count;
        }

        public int Capacity => _capacity;
        public IReadOnlyList<Slot> Slots => _slots;

        private Flashlight? _flashlight;
        private PlayerStats? _stats;

        /// <summary>
        /// 运行时绑定物品清单。正常接线由场景搭建批写入；
        /// 此处开放是给测试与将来的热载工具用（无清单时读档会明确报错而非静默丢件）。
        /// </summary>
        public void BindCatalog(ItemCatalog? catalog)
        {
            _catalog = catalog;
        }

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;
            ItemCarrier.Current = this;

            // 同物体组件直读的等价：父节点（Player 根）子树懒找（P1b 挂载约定）
            Node3D? root = GetParent() as Node3D;
            if (root != null)
            {
                _flashlight = FindDescendant<Flashlight>(root);
                _stats = FindDescendant<PlayerStats>(root);
            }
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

            if (Instance == this)
            {
                Instance = null;

                // 只摘掉自己：重跑搭建时新背包可能已经登记上了
                if (ReferenceEquals(ItemCarrier.Current, this))
                    ItemCarrier.Current = null;
            }
        }

        // ──────────────────────────────────────────────
        // 存档（ADR-0004：物品只记稳定 id）
        // ──────────────────────────────────────────────

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.Items.Clear();

            for (int i = 0; i < _slots.Count; i++)
            {
                Slot slot = _slots[i];
                if (slot.Item == null || slot.Count <= 0)
                    continue;

                e.Data.Items.Add(new ItemSlotSaveData
                {
                    ItemId = ItemCatalog.KeyOf(slot.Item),
                    Count = slot.Count
                });
            }
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            _slots.Clear();

            if (e.Data != null && e.Data.Items != null)
            {
                for (int i = 0; i < e.Data.Items.Count; i++)
                {
                    ItemSlotSaveData saved = e.Data.Items[i];

                    if (_slots.Count >= _capacity)
                    {
                        GD.PushWarning($"[Save] 背包容量不足，丢弃存档第 {i + 1} 格「{saved.ItemId}」");
                        continue;
                    }

                    if (!TryResolveItem(saved.ItemId, out ItemData? item) || item == null)
                        continue;

                    int stackMax = Mathf.Max(1, item.MaxStack);
                    _slots.Add(new Slot
                    {
                        Item = item,
                        Count = Mathf.Clamp(saved.Count, 1, stackMax)
                    });
                }
            }

            // 只报一次变化，避免逐格触发拾取通知
            EventBus.Publish(new InventoryChangedEvent());
        }

        private bool TryResolveItem(string itemId, out ItemData? item)
        {
            item = null;

            if (_catalog == null)
            {
                GD.PrintErr("[Save] 背包未接线 ItemCatalog，无法还原物品。请重跑场景搭建批。");
                return false;
            }

            if (_catalog.TryResolve(itemId, out item))
                return true;

            GD.PushWarning($"[Save] 物品 id「{itemId}」在 ItemCatalog 中不存在，已跳过。");
            item = null;
            return false;
        }

        /// <summary>
        /// 入包。先补现有堆叠，再开空格。满则拒收：装不下「全部」count 时整笔拒收并返回 false，
        /// 世界物保留、玩家腾挪空间后再拾——绝不静默吞掉装不下的余量（TD-0007）。
        /// </summary>
        public bool Add(ItemData? item, int count = 1)
        {
            if (item == null || count <= 0)
                return false;

            int stackMax = Mathf.Max(1, item.MaxStack);

            // 先算「最多能装多少」而不动格子——判定是否装得下全部，决定整笔拒收还是落格。
            int remaining = count;
            foreach (Slot slot in _slots)
            {
                if (slot.Item != item || slot.Count >= stackMax)
                    continue;

                remaining -= Mathf.Min(remaining, stackMax - slot.Count);
                if (remaining <= 0)
                    break;
            }

            int freeSlots = Mathf.Max(0, _capacity - _slots.Count);
            if (freeSlots > 0)
                remaining -= Mathf.Min(remaining, freeSlots * stackMax);

            if (remaining > 0)
            {
                EventBus.Publish(new NoticeEvent(
                    $"背包放不下{item.DisplayName}×{count}（还差 {remaining}），已保留原物"));
                return false;
            }

            // 装得下全部：正式落格（先补现有堆叠，再开空格）
            remaining = count;
            foreach (Slot slot in _slots)
            {
                if (slot.Item != item || slot.Count >= stackMax)
                    continue;

                int take = Mathf.Min(remaining, stackMax - slot.Count);
                slot.Count += take;
                remaining -= take;

                if (remaining <= 0)
                    break;
            }

            while (remaining > 0 && _slots.Count < _capacity)
            {
                int take = Mathf.Min(remaining, stackMax);
                _slots.Add(new Slot { Item = item, Count = take });
                remaining -= take;
            }

            EventBus.Publish(new ItemPickedUpEvent(item.DisplayName, count));
            EventBus.Publish(new InventoryChangedEvent());
            return true;
        }

        /// <summary>
        /// 使用指定格。无效果物品不允许"使用"。
        /// </summary>
        public bool Use(int index)
        {
            if (index < 0 || index >= _slots.Count)
                return false;

            Slot slot = _slots[index];
            ItemData? item = slot.Item;

            if (item == null)
                return false;

            if (item.Effect == ItemUseEffect.None)
            {
                EventBus.Publish(new NoticeEvent(item.DisplayName + "不能直接使用。"));
                return false;
            }

            if (!ApplyEffect(item))
                return false;

            slot.Count--;
            if (slot.Count <= 0)
                _slots.RemoveAt(index);

            EventBus.Publish(new ItemUsedEvent(item.DisplayName));
            EventBus.Publish(new InventoryChangedEvent());
            return true;
        }

        /// <summary>
        /// 丢弃整格。
        /// </summary>
        public void Drop(int index)
        {
            if (index < 0 || index >= _slots.Count)
                return;

            string name = _slots[index].Item != null ? _slots[index].Item!.DisplayName : "物品";
            _slots.RemoveAt(index);
            EventBus.Publish(new NoticeEvent($"已丢弃 {name}"));
            EventBus.Publish(new InventoryChangedEvent());
        }

        // ──────────────────────────────────────────────
        // 跑腿交接（IItemCarrier，F-0011）
        // 按稳定 id 计数与扣减，跨格累加；不足时整体失败，绝不部分扣走。
        // ──────────────────────────────────────────────

        /// <summary>身上该物品 id 的总件数。未知 id 或未登记 id 的物品不计入（返回 0）。</summary>
        public int CountOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return 0;

            int total = 0;

            for (int i = 0; i < _slots.Count; i++)
            {
                Slot slot = _slots[i];
                if (slot.Item == null || slot.Count <= 0)
                    continue;

                if (ItemCatalog.KeyOf(slot.Item) == itemId)
                    total += slot.Count;
            }

            return total;
        }

        /// <summary>
        /// 交出指定件数。不足则一件都不动并返回 false——
        /// 跑腿要的是"东西确实在手上"，扣走半份会让任务状态与背包各说各话。
        /// </summary>
        public bool Consume(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0)
                return false;

            if (CountOf(itemId) < count)
                return false;

            int remaining = count;

            for (int i = _slots.Count - 1; i >= 0 && remaining > 0; i--)
            {
                Slot slot = _slots[i];
                if (slot.Item == null || slot.Count <= 0)
                    continue;

                if (ItemCatalog.KeyOf(slot.Item) != itemId)
                    continue;

                int take = Mathf.Min(remaining, slot.Count);
                slot.Count -= take;
                remaining -= take;

                if (slot.Count <= 0)
                    _slots.RemoveAt(i);
            }

            if (remaining > 0)
            {
                // 走到这里说明计数与格子对不上（CountOf 已保证不会），宁可原样退回也不能吞事件
                GD.PrintErr($"[Inventory] Consume 扣减不完整：{itemId} 仍缺 {remaining} 件");
                EventBus.Publish(new InventoryChangedEvent());
                return false;
            }

            EventBus.Publish(new InventoryChangedEvent());
            return true;
        }

        /// <summary>
        /// 从左到右找第一个真正可用的物品并使用。
        /// 注意：当前没有任何调用方（源仓同注释）；面板里的 Q 走 InventoryPanel 的选中格 Use。
        /// </summary>
        public void QuickUseFirstUsable()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Item != null && _slots[i].Item!.Effect != ItemUseEffect.None)
                {
                    Use(i);
                    return;
                }
            }
        }

        private bool ApplyEffect(ItemData item)
        {
            switch (item.Effect)
            {
                case ItemUseEffect.Battery:
                    if (_flashlight == null)
                        return false;
                    _flashlight.AddBattery(item.EffectAmount);
                    return true;

                case ItemUseEffect.Stamina:
                    if (_stats == null)
                        return false;
                    _stats.RestoreStamina(item.EffectAmount);
                    return true;

                case ItemUseEffect.Sanity:
                    var sanity = GameManager.Instance != null ? GameManager.Instance.Sanity : null;
                    if (sanity == null)
                        return false;
                    sanity.Restore(item.EffectAmount, item.DisplayName);
                    return true;

                case ItemUseEffect.PressureReduce:
                    var pressure = GameManager.Instance != null ? GameManager.Instance.Pressure : null;
                    if (pressure == null)
                        return false;

                    float before = pressure.PressureValue;
                    pressure.ReducePressure(item.EffectAmount, item.DisplayName);
                    float relieved = before - pressure.PressureValue;

                    // 压抑已见底：不消耗物品。安宁之物是本作唯一的喘息资源，
                    // 在 0 点上一口吃掉等于凭空毁掉玩家的一次未来收益
                    if (relieved <= 0.01f)
                    {
                        EventBus.Publish(new NoticeEvent(item.DisplayName + "：你心里暂时没什么可放下的。"));
                        return false;
                    }

                    // 报实际生效量（被 0 下限削掉的部分不算），与压抑变动记录口径一致
                    EventBus.Publish(new NoticeEvent(
                        item.DisplayName + "：压抑 -" + relieved.ToString("F1")));
                    return true;

                default:
                    return false;
            }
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
