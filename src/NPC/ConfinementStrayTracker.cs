using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// 禁足滞留判定（F-0006 AC5）。处分生效的自由时段里，玩家在宿舍区外
    /// 连续停留超过阈值即记违规。
    ///
    /// 计时以 TimeChangedEvent 为节拍（一个事件 = 一个游戏分钟），
    /// 于是自动跟随暂停与倍速，不必自己累 deltaTime。
    /// 代价要写明白：调试工具的插时间会瞬间灌满阈值，
    /// 那是调试工具既定行为在正常路径上的体现，不是判定写错。
    /// 与抓捕的分工：抓捕只在熄灯后，本判定只管被封锁的自由时段，两者场景不重叠。
    ///
    /// Godot 迁移注记（P1d 第 10 批）：MonoBehaviour→Node；OnEnable/OnDisable→
    /// _EnterTree/_ExitTree；StrayMeter 纯逻辑在 Core/PatrolRules（xUnit 直测）。
    /// </summary>
    public partial class ConfinementStrayTracker : Node
    {
        /// <summary>离区连续多少游戏分钟后记违规（1 游戏分钟 = 1 真实秒）。</summary>
        [Export] private int _limitMinutes = GameConstants.ConfinementStrayLimitMinutes;
        /// <summary>每次触发的违规分。比抓捕的 +3 轻：自由时段离校属违纪，夜游属顶风。</summary>
        [Export] private int _violationAmount = 1;

        private readonly StrayMeter _meter = new StrayMeter();

        private bool _confinementActive;
        private bool _playerInDormitory;
        private TimePeriod _currentPeriod;

        /// <summary>当前连续离区分钟数，供调试面板读取。</summary>
        public int StrayMinutes => _meter.Minutes;

        public override void _EnterTree()
        {
            EventBus.Subscribe<ConfinementStateChangedEvent>(OnConfinementChanged);
            EventBus.Subscribe<DormitoryZoneChangedEvent>(OnDormitoryZoneChanged);
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<ConfinementStateChangedEvent>(OnConfinementChanged);
            EventBus.Unsubscribe<DormitoryZoneChangedEvent>(OnDormitoryZoneChanged);
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _Ready()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Time != null)
                _currentPeriod = gm.Time.CurrentPeriod;
        }

        private void OnConfinementChanged(ConfinementStateChangedEvent e)
        {
            _confinementActive = e.Active;

            // 处分解除即清零，免得带着上一轮的进度等待下一次封锁
            if (!e.Active)
                _meter.Reset();
        }

        private void OnDormitoryZoneChanged(DormitoryZoneChangedEvent e)
        {
            _playerInDormitory = e.Inside;
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            _currentPeriod = e.NewPeriod;

            // 进入上课/就寝等不受管的时段，本轮离区时长不再有意义
            if (!PatrolRules.IsConfinementWatchPeriod(e.NewPeriod))
                _meter.Reset();
        }

        private void OnTimeChanged(TimeChangedEvent e)
        {
            _meter.Tick(IsCounting());

            if (!_meter.Tripped(_limitMinutes))
                return;

            Trip();
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            // 滞留计时刻意不入档：读档瞬间补算成"已超时"会凭空记违规，玩家无从辩解
            _meter.Reset();
        }

        private bool IsCounting()
        {
            if (!_confinementActive)
                return false;

            if (_playerInDormitory)
                return false;

            return PatrolRules.IsConfinementWatchPeriod(_currentPeriod);
        }

        private void Trip()
        {
            _meter.Reset();

            GameManager.Instance?.Violation?.AddViolation(_violationAmount, "禁足期间擅自离校");
            EventBus.Publish(new NoticeEvent("禁足期间擅自离校，记违规一次。"));
        }
    }
}
