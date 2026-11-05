using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 课外减压活动点（E2 / F-0013-E2，GDD §3.6-E：篮球/跑步/图书馆/小卖部——减压与"喘息"的主要途径）。
    /// kind 决定行为。仅**自由时段**可用（课外=自由时段的事，其他时段拒绝并说明）；每处每日一次
    /// （运行时状态不落档，同 MealState 口径）；每次耗时 30 分钟（占用自由时段本身，GDD 的"喘息"）。
    ///
    /// 小卖部走钱（C2 饭卡）：余额不足优雅拒绝（同打饭口径），不欠款不耗时。
    /// 效果数值全部锁 GameConstants（RecreationRules 纯函数），压抑走 ReducePressure（极少数可降低的合法途径）。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：[SerializeField] _kind 枚举单值 → [Export]（GD0102
    /// 仅限枚举数组）；OnEnable/OnDisable→_EnterTree/_ExitTree。
    /// </summary>
    public partial class RecreationSpot : InteractableObject
    {
        [Export] private RecreationKind _kind = RecreationKind.Basketball;
        [Export] private string _spotId = "rec_basketball";

        private int _currentDay = 1;     // 由 DayChangedEvent 缓存（同 MoneySystem 口径——
        private int _lastUsedDay = -1;   // 每处每日一次（运行时状态，不落档）
                                         //  gm.CurrentDay 不随手动换日事件变化，B3/B4 老课）

        /// <summary>活动种类（审计用它核对 kind 集合完整且不重复）。</summary>
        public RecreationKind Kind => _kind;

        /// <summary>活动点 id（审计核对与源仓逐字一致；串 id 会串「每处每日一次」记账）。</summary>
        public string SpotId => _spotId;

        public override void _EnterTree()
        {
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            _currentDay = e.NewDay;
        }

        /// <summary>供场景搭建工具设置活动种类。</summary>
        public void Configure(RecreationKind kind, string spotId)
        {
            _kind = kind;
            _spotId = spotId;
        }

        public override void Interact(Node interactor)
        {
            GameManager? gm = GameManager.Instance;
            TimeManager? time = gm != null ? gm.Time : null;
            if (gm == null || time == null)
                return;

            if (time.CurrentPeriod != TimePeriod.FreeTime)
            {
                EventBus.Publish(new NoticeEvent("现在不是课外活动时间——放学了再来（17:30-18:30）。"));
                return;
            }

            if (_lastUsedDay == _currentDay)
            {
                EventBus.Publish(new NoticeEvent("这地方今天已经来过了，明天再来吧。"));
                return;
            }

            // 小卖部走钱（C2 饭卡）：余额不足优雅拒绝——不耗时、不占用当日次数
            int cost = RecreationRules.CostFor(_kind);
            MoneySystem? money = MoneySystem.Instance;
            if (cost > 0 && money != null && !money.TrySpend(cost, "小卖部-零食"))
                return;

            _lastUsedDay = _currentDay;
            time.AdvanceMinutes(RecreationRules.MinutesCost());

            float sanity = RecreationRules.SanityFor(_kind);
            float relief = RecreationRules.PressureReliefFor(_kind);
            if (sanity > 0f && gm.Sanity != null)
                gm.Sanity.Restore(sanity, "课外活动");
            if (relief > 0f && gm.Pressure != null)
                gm.Pressure.ReducePressure(relief, "课外活动");

            EventBus.Publish(new NoticeEvent($"{SpotName(_kind)}：出了一身汗，脑子清亮多了" +
                $"（理智 +{sanity:0}，压抑 -{relief:0}）。"));
        }

        private static string SpotName(RecreationKind kind)
        {
            switch (kind)
            {
                case RecreationKind.Basketball: return "打了会儿篮球";
                case RecreationKind.Running:    return "绕着操场跑了圈";
                case RecreationKind.Reading:    return "在图书馆门前看了会儿书";
                default:                        return "在小卖部买了包零食";
            }
        }
    }
}
