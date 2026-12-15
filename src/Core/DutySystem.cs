using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 值日与卫生检查系统（B3 / F-0013-B3）。房间清洁度（0-100）是**运行时**状态：
    /// 周内累积（每过一夜自然变脏、值日打扫回升），周六内务时段做检查评分，
    /// 新的一周复位回本周起始值。
    ///
    /// 路线丙：不进存档（v5 不变）——读档回到本周起点即可。
    ///
    /// 日期用 DayChangedEvent 缓存（缓存钟口径）：GameManager.CurrentDay
    /// 由 TimeManager 自行推进、不随外部事件变化，若拿它判"今天是不是周六"，测试里手动
    /// 发换日事件就会永远判不出来。缓存钟既与先例一致，也让无头验证可确定性复现。
    ///
    /// 结算分工（Core 不引用 NPC）：信任增减经 DutyInspectionEvent 由 DialogueSystem 记账；
    /// 压抑增减走 GameManager.Pressure（Core→Core）；通知走事件总线。
    /// 评分与增量一律调 DutyRules 纯函数，本类不做第二套算术。
    /// Godot 迁移注记（P1a 第 5 批）：MonoBehaviour → Node；OnEnable/OnDisable → _EnterTree/_ExitTree；
    /// Debug.Log → GD.Print；SceneSetupProbe 为 Unity 场景管理专属，不迁移。
    /// </summary>
    public partial class DutySystem : Node
    {
        public static DutySystem? Instance { get; private set; }

        [Export] private float _cleanliness = GameConstants.DutyWeekStart;

        private int _currentDay = 1;          // 由 DayChangedEvent 缓存
        private int _lastResetDay;            // 上次"本周起始值"锚定所在天
        private int _lastSweepDay;            // 每日至多扫一次
        private int _lastInspectionDay;       // 每周至多检查一次

        public float Cleanliness => _cleanliness;

        public override void _Ready()
        {
            Instance = this;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            if (Instance == this)
                Instance = null; // Godot 迁移注记：对应 Unity OnDestroy 后引擎 null 化
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            _currentDay = e.NewDay;

            // 换周：回到本周起始值（否则周内累积会跨周叠加，周六检查永远判不合格）
            if (DutyRules.NeedsWeeklyReset(_lastResetDay, e.NewDay))
            {
                _cleanliness = GameConstants.DutyWeekStart;
                _lastResetDay = e.NewDay;
                return;
            }

            // 同一周内：过了一夜，自然变脏
            _lastResetDay = e.NewDay;
            _cleanliness = DutyRules.NextCleanlinessAfterNight(_cleanliness);
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            if (e.NewPeriod != TimePeriod.DormitoryDuty)
                return;

            if (!DutyRules.IsInspectionDay(_currentDay))
                return;

            // 同一周六重复进入内务时段不重复结算
            if (_currentDay == _lastInspectionDay)
                return;

            _lastInspectionDay = _currentDay;
            Inspect();
        }

        private void Inspect()
        {
            DutyGrade grade = DutyRules.Grade(_cleanliness);
            int trustDelta = DutyRules.TrustDeltaFor(grade);
            float pressureDelta = DutyRules.PressureDeltaFor(grade);

            // 对象先选室友周晚（离得最近、人设话最多）；全班连累等 D 块社交玩法再扩
            if (trustDelta != 0)
                EventBus.Publish(new DutyInspectionEvent("roommate_a", trustDelta));

            GameManager? gm = GameManager.Instance;
            if (gm != null && gm.Pressure != null && pressureDelta > 0f)
                gm.Pressure.AddPressure(pressureDelta, "卫生检查");
            else if (gm != null && gm.Pressure != null && pressureDelta < 0f)
                gm.Pressure.ReducePressure(-pressureDelta, "卫生检查");

            EventBus.Publish(new NoticeEvent(NoticeFor(grade)));
            GD.Print($"[Duty] 周六检查：{GradeName(grade)}，清洁度 {_cleanliness:0.#}");
        }

        /// <summary>
        /// 值日扫一次地。每日至多一次（按缓存的天号判定），返回是否扫成。
        /// 注：周六当天再扫已进不了本周评分（检查在进内务时段时就结算了）——
        /// 这正是"突击检查只看平时维持"的语义，不需要额外拦一道。
        /// </summary>
        public bool TrySweep()
        {
            if (_currentDay <= 0 || _currentDay == _lastSweepDay)
                return false;

            _cleanliness = DutyRules.NextCleanlinessAfterSweep(_cleanliness);
            _lastSweepDay = _currentDay;
            return true;
        }

        /// <summary>今日是否检查日（周六）——供 DutyStation 给更准的拒绝理由。</summary>
        public bool IsInspectionToday => DutyRules.IsInspectionDay(_currentDay);

        /// <summary>今日是否已扫过（DutyStation 据此把拒绝理由说准）。</summary>
        public bool SweptToday => _currentDay > 0 && _lastSweepDay == _currentDay;

        /// <summary>DebugTool 读数 / 测试夹具：直接设定清洁度（夹 0-100）。</summary>
        public void DebugSetCleanliness(float value)
        {
            _cleanliness = Mathf.Clamp(value, 0f, 100f);
        }

        private static string GradeName(DutyGrade grade)
        {
            switch (grade)
            {
                case DutyGrade.Excellent: return "优秀";
                case DutyGrade.Good:      return "合格";
                default:                  return "不合格";
            }
        }

        private static string NoticeFor(DutyGrade grade)
        {
            switch (grade)
            {
                case DutyGrade.Excellent:
                    return "周六查寝：宿舍窗明几净，检查的学长点了点头，周晚脸上也有光。";
                case DutyGrade.Good:
                    return "周六查寝：地扫过、东西也归了位，平平过——没什么可挑的。";
                default:
                    return "周六查寝：地上一层灰和碎纸屑——「这周谁值的日？」全屋跟着挨了批。";
            }
        }
    }
}
