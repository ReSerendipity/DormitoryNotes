using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// 跑腿取物点（F-0011）：能反复给出物品的交互物——食堂窗口、地上那份失物。
    ///
    /// 与 ItemPickup 的区别是刻意的：本组件**不记「已取走」、不入档**。
    /// 存在理由：跑腿物品可能被玩家自己丢弃（背包面板有丢弃按钮），
    /// 若沿用一次性拾取，物品状态会永久留在 TakenPickupIds 里，
    /// 这趟任务从此再也完不成，而玩家什么提示都拿不到。
    /// 取物点留在原地 = 丢弃后可回头再取，任务永不死锁。
    ///
    /// 时段限制走「可交互但拒绝并说明」，不走 SetEnabled(false)：
    /// 禁用后 InteractionSystem 连提示都不给，玩家只会觉得"这窗口是死的"。
    /// Godot 迁移注记（P2 场景接线·取物点块，第 32 批）：MonoBehaviour→
    /// InteractableObject(Node3D)（P1b 挂载约定：碰撞体在子、交互件在根）；
    /// Awake/OnDestroy→_Ready/_ExitTree；OnEnable/OnDisable→_EnterTree/_ExitTree；
    /// transform.localScale=zero 的"收走"读感同式直译。判定逻辑逐字直迁。
    /// </summary>
    public partial class ErrandItemSource : InteractableObject
    {
        private Core.Data.ItemData? _item;
        private int _count = 1;

        /// <summary>服务的跑腿 id（ErrandCatalog.Errands[].Id）。用于登记取物点锚点。</summary>
        private string _errandId = "";

        /// <summary>只在这些时段给东西（空 = 不限时段）。食堂窗口只认饭点。</summary>
        private TimePeriod[] _availablePeriods = new TimePeriod[0];

        /// <summary>
        /// 时段结束后的营业尾巴（游戏分钟，0 = 严格按时段）。
        /// 与 GameConstants.MealTailMinutes 同口径（单源常量，试玩节奏口径变更）：早餐取物窗
        /// 07:30–07:49 仍可取，07:50 起关窗并给关闭文案。
        /// </summary>
        private int _tailMinutes;

        /// <summary>不在时段内时的说明。</summary>
        private string _closedNotice = "这会儿这儿不给东西。";

        /// <summary>物品交还后是否收走这个取物点（失物 = true，食堂窗口 = false）。</summary>
        private bool _hideAfterCompleted = true;

        private bool _hidden;

        /// <summary>供搭建工具写入关联跑腿与物品，避免依赖 Inspector 手填。</summary>
        public void Configure(Core.Data.ItemData item, int count, string errandId)
        {
            _item = item;
            _count = count > 0 ? count : 1;
            _errandId = errandId;
        }

        /// <summary>可取时段（空数组 = 不限）。给搭建工具留公开写入口。</summary>
        public void SetAvailablePeriods(TimePeriod[] periods, int tailMinutes = 0)
        {
            _availablePeriods = periods ?? new TimePeriod[0];
            _tailMinutes = tailMinutes > 0 ? tailMinutes : 0;
        }

        /// <summary>不在时段内的说明文案。</summary>
        public void SetClosedNotice(string notice)
        {
            _closedNotice = notice;
        }

        /// <summary>交还后是否收走取物点。</summary>
        public void SetHideAfterCompleted(bool hide)
        {
            _hideAfterCompleted = hide;
        }

        public override void _Ready()
        {
            if (!string.IsNullOrEmpty(_errandId))
                ErrandAnchors.Register(ErrandAnchors.ItemKey(_errandId), this);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<ErrandCompletedEvent>(OnErrandCompleted);

            if (!string.IsNullOrEmpty(_errandId))
                ErrandAnchors.Unregister(ErrandAnchors.ItemKey(_errandId), this);
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<ErrandCompletedEvent>(OnErrandCompleted);
        }

        public override void Interact(Node interactor)
        {
            InventorySystem? inventory = InventorySystem.Instance;

            if (_hidden || inventory == null || _item == null)
                return;

            if (!IsInOpenPeriod())
            {
                EventBus.Publish(new NoticeEvent(_closedNotice));
                return;
            }

            // 背包放不下时 Add 自己会提示，这里不重复播报
            inventory.Add(_item, _count);
        }

        private void OnErrandCompleted(ErrandCompletedEvent e)
        {
            if (!_hideAfterCompleted || string.IsNullOrEmpty(_errandId))
                return;

            if (e.ErrandId != _errandId)
                return;

            _hidden = true;
            SetEnabled(false);
            Scale = Vector3.Zero;
        }

        /// <summary>
        /// 当前是否处在给东西的时段（时段 + 尾巴口径）。时钟未就绪（测试或极早期）一律放行，
        /// 拿"取不到东西"当启动顺序的惩罚不值得。
        /// </summary>
        private bool IsInOpenPeriod()
        {
            if (_availablePeriods == null || _availablePeriods.Length == 0)
                return true;

            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.Time == null)
                return true;

            TimeManager clock = gm.Time;
            if (IsAvailablePeriod(clock.CurrentPeriod))
                return true;

            // 尾巴：时段结束后 tail 分钟内，上一时段若在开放时段内则继续给东西
            // （与 CanteenWindow 同口径；判定与关闭文案同源，不出现"文案说开了、判定说关"）。
            if (_tailMinutes > 0)
            {
                int elapsed = TimeRules.MinutesSincePeriodStart(clock.CurrentTime, gm.CurrentWeekday);
                if (elapsed < _tailMinutes)
                {
                    int previousMinute = clock.CurrentTime - elapsed - 1;
                    if (previousMinute < 0)
                        previousMinute += GameConstants.MinutesPerDay;
                    return IsAvailablePeriod(TimeRules.GetPeriod(previousMinute, gm.CurrentWeekday));
                }
            }

            return false;
        }

        private bool IsAvailablePeriod(TimePeriod period)
        {
            for (int i = 0; i < _availablePeriods.Length; i++)
            {
                if (_availablePeriods[i] == period)
                    return true;
            }

            return false;
        }
    }
}
