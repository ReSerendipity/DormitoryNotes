using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// 校园人口调度器。两件事：
    /// 1. 按时段决定"谁在场"——早操时全体在跑道列队，上课时段走廊只剩零星几人，熄灯后只有回宿舍的人流。
    /// 2. 按压抑值决定"谁开始不对劲"——面壁、死循环、被看就消失、慌乱奔跑。
    ///
    /// 缺席/异常都只切换可见性与行为，不销毁对象，避免引用失效。
    ///
    /// Godot 迁移注记（P1d 第 10 批）：MonoBehaviour→Node；OnEnable/OnDisable→
    /// _EnterTree/_ExitTree；Mathf.RoundToInt/Clamp01/Floor 同名直用。
    /// </summary>
    public partial class CampusPopulationDirector : Node
    {
        private StudentNPC[] _queueStudents = new StudentNPC[0];
        private StudentNPC[] _strollStudents = new StudentNPC[0];

        [ExportGroup("各时段日常人流出勤比例")]
        [Export] private float _attendanceBreakfast = 0.8f;
        [Export] private float _attendanceClass = 0.15f;
        [Export] private float _attendanceLunch = 0.6f;
        [Export] private float _attendanceNoon = 0.25f;
        [Export] private float _attendanceFree = 0.75f;
        [Export] private float _attendanceStudy = 0.7f;
        [Export] private float _attendanceLightsOut = 0.35f;
        [Export] private float _attendanceDawn = 0.2f;       // 清晨洗漱：多在宿舍，校园人流少
        [Export] private float _attendanceDormDuty = 0.3f;   // 宿舍内务（洗澡/洗漱/洗衣服）
        [Export] private float _attendanceDormStudy = 0.15f; // 宿舍自习（熄灯前，极少外出）
        [Export] private float _attendanceDefault = 0.5f;

        /// <summary>周日人流系数（半休日）：乘在各时段出勤比例上。周六同工作日不缩放。</summary>
        [Export] private float _sundayAttendanceFactor = GameConstants.SundayAttendanceFactor;

        private PressureStage _stage = PressureStage.Normal;
        private TimePeriod _period = TimePeriod.Dawn;
        private Weekday _weekday = Weekday.Monday;

        /// <summary>
        /// 由场景搭建工具写入两组学生。
        /// </summary>
        public void Setup(StudentNPC[] queueStudents, StudentNPC[] strollStudents)
        {
            _queueStudents = queueStudents;
            _strollStudents = strollStudents;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<PressureStageChangedEvent>(OnPressureStageChanged);
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<PressureStageChangedEvent>(OnPressureStageChanged);
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
        }

        public override void _Ready()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                if (gm.Pressure != null)
                    _stage = gm.Pressure.CurrentStage;
                if (gm.Time != null)
                    _period = gm.Time.CurrentPeriod;
                _weekday = gm.CurrentWeekday;
            }

            Refresh();
        }

        private void OnPressureStageChanged(PressureStageChangedEvent e)
        {
            _stage = e.NewStage;
            Refresh();
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            _period = e.NewPeriod;
            Refresh();
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            // 新的一天重抽异常分布，避免每天都是同一批人不对劲
            _weekday = e.NewWeekday;
            Refresh();
        }

        private void Refresh()
        {
            bool exerciseTime = _period == TimePeriod.MorningExercise;

            // 方阵：非早操时段整体缺席（他们进教室了）
            ApplyGroup(_queueStudents, exerciseTime ? 1f : 0f, allowAnomaly: exerciseTime);

            float attendance = _period switch
            {
                TimePeriod.Dawn => _attendanceDawn,
                TimePeriod.Breakfast => _attendanceBreakfast,
                TimePeriod.MorningStudy => _attendanceStudy,
                TimePeriod.MorningClass => _attendanceClass,
                TimePeriod.Lunch => _attendanceLunch,
                TimePeriod.NoonBreak => _attendanceNoon,
                TimePeriod.AfternoonClass => _attendanceClass,
                TimePeriod.FreeTime => _attendanceFree,
                TimePeriod.EveningStudy => _attendanceStudy,
                TimePeriod.DormitoryDuty => _attendanceDormDuty,
                TimePeriod.DormStudy => _attendanceDormStudy,
                TimePeriod.LightsOut => _attendanceLightsOut,
                _ => _attendanceDefault
            };

            // 周日为半休日：人流显著低于工作日（F-0005 AC）；周六同工作日不缩放。
            // 只缩放日常人流，早操方阵照常（周日上午照常上课）。
            if (_weekday == Weekday.Sunday)
                attendance *= _sundayAttendanceFactor;

            ApplyGroup(_strollStudents, attendance, allowAnomaly: true);
        }

        private void ApplyGroup(StudentNPC[] group, float attendance, bool allowAnomaly)
        {
            if (group == null)
                return;

            int total = group.Length;
            int present = Mathf.RoundToInt(total * Mathf.Clamp(attendance, 0f, 1f));

            for (int i = 0; i < total; i++)
            {
                StudentNPC student = group[i];
                if (student == null)
                    continue;

                // 以索引+时段+压抑阶段做确定性挑选，
                // 这样同一帧内多次调用结果一致，也不会随机到"每次看都不是同一个人"
                bool absent = i >= present;
                if (absent || !allowAnomaly)
                {
                    student.ApplyBehavior(StudentBehavior.Absent);
                    student.ApplyDissonance(StudentNPC.DissonanceKind.None);
                }
                else
                {
                    // 2026-09-06 收敛（GDD §6.1b）：旧版重诡异行为停用——
                    // 观感层只派发疏离三表现（走近/询问即恢复），正常行走为基准线。
                    student.ApplyBehavior(StudentBehavior.Walk);
                    student.ApplyDissonance(PickDissonance(i));
                }
            }
        }

        /// <summary>
        /// 疏离三表现收敛表（GDD §6.1b 2026-09-06 版逐值）：
        /// Normal 全正常；Unease 疏离 8%；Distortion 停顿 12%+疏离 10%；
        /// Collapse 回避 18%+停顿 12%+疏离 10%；Abyss 回避 25%+停顿 18%+疏离 12%。
        /// </summary>
        private StudentNPC.DissonanceKind PickDissonance(int index)
        {
            float roll = StableRoll(index);

            return _stage switch
            {
                PressureStage.Unease => roll < 0.08f
                    ? StudentNPC.DissonanceKind.Ignore : StudentNPC.DissonanceKind.None,
                PressureStage.Distortion => roll < 0.12f
                    ? StudentNPC.DissonanceKind.Pause
                    : roll < 0.22f ? StudentNPC.DissonanceKind.Ignore
                    : StudentNPC.DissonanceKind.None,
                PressureStage.Collapse => roll < 0.18f
                    ? StudentNPC.DissonanceKind.Detour
                    : roll < 0.30f ? StudentNPC.DissonanceKind.Pause
                    : roll < 0.40f ? StudentNPC.DissonanceKind.Ignore
                    : StudentNPC.DissonanceKind.None,
                PressureStage.Abyss => roll < 0.25f
                    ? StudentNPC.DissonanceKind.Detour
                    : roll < 0.43f ? StudentNPC.DissonanceKind.Pause
                    : roll < 0.55f ? StudentNPC.DissonanceKind.Ignore
                    : StudentNPC.DissonanceKind.None,
                _ => StudentNPC.DissonanceKind.None
            };
        }

        private float StableRoll(int index)
        {
            int salt = (int)_stage * 31 + (int)_period * 7 + (GameManager.Instance?.CurrentDay ?? 1);
            // 0.13 必须带 f：无后缀是小数字面量(double)，赋给 float 会报 CS0266
            float x = (index + 1) * 0.6180339887f + salt * 0.13f;
            return x - Mathf.Floor(x);
        }
    }
}
