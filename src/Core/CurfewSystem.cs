using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 熄灯后查寝系统（B4 / F-0013-B4）。挂在 GameManager 下随其常驻。
    ///
    /// 要做的事：维护**宿舍分**（持久，落档 v6），并在每晚午夜点名（次日 00:15，
    /// 即 <see cref="GameConstants.RollCallMinute"/>）时判定：仍在熄灯时段 + 人在宿舍内 +
    /// 今晚还没上床 → 记一次未就寝（扣宿舍分 + 违规分走既有 ViolationManager + 压抑 + 通知）。
    ///
    /// **为什么必须靠 SleptEvent 而不是看时段**：睡觉是把时钟快进到清晨，快进途中时段仍落在
    /// 熄灯内（23:35→05:30 全程 LightsOut，还跨午夜）。所以"睡着的人"和"熬夜没睡的人"
    /// 在时段上完全一样，光判时段会把睡着的玩家也记成未就寝。就寝信号由 DormBed 显式发
    /// （SleptEvent），这也是 backlog 要求的"与床位/睡眠联动"。
    ///
    /// 分工边界：宿舍**内部**纪律归本系统；熄灯后跑到公共空间归 F-0016 巡逻（F-0006 已收口勿动），
    /// 故点名前判 <see cref="AreaRegistry.IsInsideDormitory"/>，不抢同一件事。
    ///
    /// 存档：宿舍分走 Collect/Apply 事件自报告（ADR-0004，同 DirtSystem）。
    ///
    /// Godot 迁移注记（P2 直迁批，第 34 批）：MonoBehaviour→Node（P1a 先例：Awake/OnDestroy
    /// →_Ready Instance 守卫；OnEnable/OnDisable→_EnterTree/_ExitTree）；Unity SceneSetupProbe.HasCurfew
    /// 为 Unity 侧审计探针，Godot 自检走 P1aSelfTest 断言，不设镜像位。判定逻辑逐字直迁。
    /// </summary>
    public partial class CurfewSystem : Node
    {
        public static CurfewSystem? Instance { get; private set; }

        private int _dormScore = GameConstants.DormScoreStart;
        private bool _sleptTonight;      // 今晚是否上过床（进入熄灯时清零）
        private bool _recordedTonight;   // 这一夜是否已记过（进入熄灯时清零）

        public int DormScore => _dormScore;

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<SleptEvent>(OnSlept);
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<SleptEvent>(OnSlept);
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

            if (Instance == this)
                Instance = null;
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            // 进入熄灯 = 新的一夜开始：两个"今晚"标记清零（睡过与否、记过与否都重新算）
            if (e.NewPeriod == TimePeriod.LightsOut)
            {
                _sleptTonight = false;
                _recordedTonight = false;
            }
        }

        private void OnSlept(SleptEvent e)
        {
            _sleptTonight = true;
        }

        private void OnTimeChanged(TimeChangedEvent e)
        {
            if (!CurfewRules.IsRollCallMinute(e.CurrentTime))
                return;

            TimeManager? time = GameManager.Instance != null ? GameManager.Instance.Time : null;
            if (time == null || !CurfewRules.IsCurfewPeriod(time.CurrentPeriod))
                return;

            AreaRegistry? areas = AreaRegistry.Instance;
            if (areas == null || !areas.IsInsideDormitory())
                return; // 人在宿舍外：那是 F-0016 巡逻的活（GDD §4.3.2 熄灯后外出 -3）

            if (!CurfewRules.ShouldRecordAbsence(_sleptTonight, _recordedTonight))
                return;

            _recordedTonight = true;
            RecordAbsence();
        }

        private void RecordAbsence()
        {
            _dormScore = CurfewRules.NextDormScore(_dormScore);

            GameManager? gm = GameManager.Instance;
            if (gm != null && gm.Violation != null)
                gm.Violation.AddViolation(GameConstants.CurfewViolationAmount, "熄灯后未就寝");
            if (gm != null && gm.Pressure != null)
                gm.Pressure.AddPressure(GameConstants.CurfewPressureDelta, "查寝被记");

            EventBus.Publish(new NoticeEvent(
                $"宿舍长站在门口点了遍人头——你的铺上空着。宿舍分 -{GameConstants.DormScorePenalty}，" +
                $"违规 +{GameConstants.CurfewViolationAmount}。明日多半要被拎去谈话。"));
            GD.Print($"[Curfew] 熄灯后未就寝被记，宿舍分 {_dormScore}");
        }

        /// <summary>DebugTool 读数 / 测试夹具：直接设定宿舍分（夹 0-初始满分）。</summary>
        public void DebugSetDormScore(int value)
        {
            _dormScore = CurfewRules.ClampScore(value);
        }

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.DormScore = _dormScore;
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data == null)
                return;

            _dormScore = CurfewRules.ClampScore(e.Data.DormScore);
        }
    }
}
