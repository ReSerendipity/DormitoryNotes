using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 左上角时间/日程显示。
    /// Godot 迁移注记（P1e 第 12 批）：MonoBehaviour→Control；TMP 富文本
    /// &lt;color=#8B0000&gt; → Label BBCode [color=...]（语法差异）；P1-2 起禁足标色
    /// 不再直译旧暗红，改取主题 token <see cref="HudTheme.DangerText"/>/<see cref="HudTheme.ToHex"/>；
    /// Start 的主动拉取 → _Ready 等价；TimeManager.FormatTime→TimeRules.FormatTime（P1a 归位）。
    /// 布局（建造段直译）：容器 465×90 顶左 (15,15)；时刻 26pt (0,0) 200×34；
    /// 周星期 16pt 下移 36 240×24；时段 16pt 下移 62 240×24。
    /// </summary>
    public partial class TimeDisplay : Control
    {
        private Label? _timeText;
        private Label? _dayText;
        private RichTextLabel? _periodText;

        private TimePeriod _lastPeriod;
        private int _lastMinute;
        private string _confinementLabel = string.Empty;

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Subscribe<ConfinementStateChangedEvent>(OnConfinementChanged);
            EventBus.Subscribe<GameLoadedEvent>(OnGameLoaded);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Unsubscribe<ConfinementStateChangedEvent>(OnConfinementChanged);
            EventBus.Unsubscribe<GameLoadedEvent>(OnGameLoaded);
        }

        public override void _Ready()
        {
            // 事件只在数值变化时发布，进入场景时先主动拉取一次当前值
            var gm = GameManager.Instance;
            if (gm == null || gm.Time == null)
                return;

            OnTimeChanged(new TimeChangedEvent(gm.Time.CurrentTime));
            OnPeriodChanged(new TimePeriodChangedEvent(TimePeriod.Dawn, gm.Time.CurrentPeriod));            OnDayChanged(new DayChangedEvent(gm.CurrentDay, gm.CurrentWeekday, gm.CurrentWeek));

            if (gm.Punishment != null)
            {
                OnConfinementChanged(new ConfinementStateChangedEvent(
                    gm.Punishment.ConfinementActive, gm.Punishment.ConfinementLabel));
            }
        }

        /// <summary>建造器接线（源仓 SerializedObject 写引用的等价；时段行为富文本）。</summary>
        public void Bind(Label time, Label day, RichTextLabel period)
        {
            _timeText = time;
            _dayText = day;
            _periodText = period;
        }

        private void OnTimeChanged(TimeChangedEvent e)
        {
            if (_timeText != null)
                _timeText.Text = TimeRules.FormatTime(e.CurrentTime);

            // 时段名跨午夜不改枚举值（LightsOut 覆盖 23:30–05:30），文案要按分钟重算
            _lastMinute = e.CurrentTime;
            RefreshPeriodText();
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            _lastPeriod = e.NewPeriod;
            RefreshPeriodText();
        }

        private void OnConfinementChanged(ConfinementStateChangedEvent e)
        {
            _confinementLabel = e.Active ? e.Label : string.Empty;
            RefreshPeriodText();
        }

        private void RefreshPeriodText()
        {
            if (_periodText == null)
                return;

            string baseText = GetPeriodDisplayName(_lastPeriod, _lastMinute);
            // P1-2：禁足标记取主题警戒色 token（原源仓暗红 #8B0000 在深蓝玻璃底上发闷）。
            _periodText.Text = string.IsNullOrEmpty(_confinementLabel)
                ? baseText
                : $"{baseText} [color={HudTheme.ToHex(HudTheme.DangerText)}]({_confinementLabel})[/color]";
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            if (_dayText != null)
                _dayText.Text = $"第{e.NewWeek}周 {GetWeekdayDisplayName(e.NewWeekday)}";
        }

        /// <summary>
        /// 读档后补刷星期行。RestoreProgress 只为防重复加压刻意不发 DayChangedEvent，
        /// 星期行因而不会自己回退——读档完成时从 GameManager 当前值补拉一次。
        /// 面板层修复，不改「星期由天数推导」的源仓模型。
        /// </summary>
        private void OnGameLoaded(GameLoadedEvent e)
        {
            var gm = GameManager.Instance;
            if (gm == null)
                return;

            OnDayChanged(new DayChangedEvent(gm.CurrentDay, gm.CurrentWeekday, gm.CurrentWeek));
        }

        public static string GetPeriodDisplayName(TimePeriod period) =>
            PeriodNames.PeriodDisplayName(period);

        public static string GetPeriodDisplayName(TimePeriod period, int minuteOfDay) =>
            PeriodNames.PeriodDisplayName(period, minuteOfDay);

        public static string GetWeekdayDisplayName(Weekday day) =>
            PeriodNames.WeekdayDisplayName(day);
    }
}
